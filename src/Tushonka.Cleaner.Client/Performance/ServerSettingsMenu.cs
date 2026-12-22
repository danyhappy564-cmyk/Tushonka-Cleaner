#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Threading;
using BepInEx.Configuration;
using BepInEx.Logging;
using System.Text.Json;
using UnityEngine;

namespace Tushonka.Cleaner.Client.Performance;

/// <summary>
/// F12 (ConfigurationManager) page for the server mod's settings, in Korean or English, applied live.
///
/// <para>The server's config.json is the source of truth: on start the menu reads the live
/// values from the server and shows them; every change is sent 0.8 s after the last edit
/// (so dragging a slider is one request), the server applies it immediately and saves it to
/// config.json, and the menu shows what the server actually kept. Network calls run on the
/// thread pool; their results are applied in <see cref="Update"/> on the main thread.</para>
///
/// <para>Setting keys stay English so the .cfg file is stable; what F12 shows comes from
/// <see cref="ConfigurationManagerAttributes.Category"/> / <see cref="ConfigurationManagerAttributes.DispName"/>.</para>
/// </summary>
internal sealed class ServerSettingsMenu
{
    private const float DebounceSeconds = 0.8f;
    private const float RetrySeconds = 10f;
    private const float RefreshSeconds = 60f;

    /// <summary>Server answered but has no CompoundingPerf route (plugin installed without the
    /// server mod, or an old server mod): nothing will change soon, so ask rarely.</summary>
    private const float MissingModRetrySeconds = 300f;

    // Stored in the .cfg, so one value carries both languages.
    private static readonly string[] LevelLabels = ["빠름 · Fastest", "균형 · Optimal (추천)", "최소 크기 · SmallestSize (바닐라)", "압축 안 함 · NoCompression"];
    private static readonly string[] LevelValues = ["Fastest", "Optimal", "SmallestSize", "NoCompression"];

    internal const string LanguageKorean = "한국어";
    internal const string LanguageEnglish = "English";

    /// <summary>The single instance used by the integrated server settings page.</summary>
    internal static ServerSettingsMenu? Instance { get; private set; }

    /// <summary>English UI (F12 texts and the status lines).</summary>
    internal static bool En;

    internal static string L(string korean, string english) => En ? english : korean;

    private readonly ManualLogSource _log;
    private readonly ConcurrentQueue<Action> _mainThread = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly List<Texts> _texts = new();

    /// <summary>What F12 shows for one entry, in both languages.</summary>
    private sealed class Texts
    {
        public ConfigurationManagerAttributes Attributes = null!;
        public Cat Category;
        public string NameKo = "", NameEn = "", DescKo = "", DescEn = "";
    }

    private readonly struct Cat(string ko, string en)
    {
        public readonly string Ko = ko;
        public readonly string En = en;
    }

    private readonly ConfigEntry<string> _language;
    private readonly ConfigEntry<bool> _s9Enabled;
    private readonly ConfigEntry<string> _s9Level;
    private readonly ConfigEntry<bool> _debugEnabled;
    private readonly ConfigEntry<int> _debugSummary;
    private readonly ConfigEntry<int> _debugSlowMs;
    private readonly ConfigEntry<int> _debugKeep;

    private bool _suppress;
    private bool _setupPending;

    internal void SetSetupPending(bool pending) => _setupPending = pending;

    internal string CurrentStage => ServerLevelPolicy.Detect(new ServerStage
    {
        S9 = _s9Enabled.Value,
        Compression = ToValue(_s9Level.Value, LevelLabels, LevelValues),
    });

    internal void ApplyStage(ServerStage s)
    {
        Set(_s9Enabled, s.S9);
        Set(_s9Level, ToLabel(s.Compression, LevelLabels, LevelValues));
    }
    internal sealed class ClientEntry
    {
        internal ConfigEntryBase Entry = null!;
        internal string CategoryKo = "", CategoryEn = "", NameKo = "", NameEn = "", DescKo = "", DescEn = "";
        /// <summary>잠금 안내(" — 원작이 맡는 중")를 붙이기 전 이름입니다. 저장소에 넣는 설정 목록은 PC마다 다른 잠금 상태를 담지 않습니다.</summary>
        internal string BaseNameKo = "", BaseNameEn = "";
        internal int Order;
    }

    /// <summary>이 메뉴의 항목과 양쪽 언어 이름. 게임이 꺼졌을 때의 SIC 설정 목록에 들어갑니다.</summary>
    internal readonly List<ClientEntry> ClientEntries = new();

    private bool _loaded;
    private bool _warned;
    private int _inFlight;
    private double _dirtyAt = -1;
    private double _nextFetchAt;
    private ServerSettingsResponse? _lastReply;
    private string? _error;
    private bool _missing;
    private string _lastResult = "";

    public ServerSettingsMenu(ConfigFile config, ManualLogSource log)
    {
        _log = log;
        Instance = this;

        var c0 = new Cat("00. 상태 · 언어", "00. Status · language");
        Status(config, c0);
        _language = Bind(config, "Language", "Language", c0, LanguageKorean, 90,
            "언어 (Language)", "Language",
            "F12 화면과 상태 줄의 언어입니다. F12는 창을 닫았다 다시 열면 바뀐 언어로 보입니다.\n" +
            "Tushonka Cleaner(zzap)를 같이 쓰면 Tushonka Cleaner의 언어를 따라갑니다.",
            "Language of this F12 page and its status lines. F12 shows the new language after you close and reopen it.\n" +
            "With Tushonka Cleaner (zzap) installed, it follows Tushonka Cleaner's language.",
            new AcceptableValueList<string>(LanguageKorean, LanguageEnglish), sendsToServer: false);

        _s9Enabled = Bind(config, "S9 FastCompression", "Enabled", true);
        _s9Level = Bind(config, "S9 FastCompression", "Level", LevelLabels[1], new AcceptableValueList<string>(LevelLabels));
        _debugEnabled = Bind(config, "Debug", "Enabled", false);
        _debugSummary = Bind(config, "Debug", "SummaryIntervalMinutes", 5, new AcceptableValueRange<int>(0, 60));
        _debugSlowMs = Bind(config, "Debug", "SlowRequestMs", 250, new AcceptableValueRange<int>(50, 5000));
        _debugKeep = Bind(config, "Debug", "KeepFiles", 10, new AcceptableValueRange<int>(1, 50));

        ApplyLanguage();
        _language.SettingChanged += (_, _) => ApplyLanguage();
    }

    // ---------------------------------------------------------------- binding helpers

    /// <summary>A server setting: names, descriptions and category come from the shared <see cref="SettingsCatalog"/>.</summary>
    private ConfigEntry<T> Bind<T>(ConfigFile config, string section, string key, T defaultValue, AcceptableValueBase? range = null)
    {
        var info = SettingsCatalog.Get(section, key);
        return Bind(config, section, key, new Cat(info.CategoryKo, info.CategoryEn), defaultValue, info.Order,
            info.NameKo, info.NameEn, info.DescriptionKo, info.DescriptionEn, range);
    }

    private ConfigEntry<T> Bind<T>(ConfigFile config, string section, string key, Cat category, T defaultValue, int order,
        string nameKo, string nameEn, string descKo, string descEn, AcceptableValueBase? range = null, bool sendsToServer = true)
    {
        string baseKo = nameKo, baseEn = nameEn;
        var attributes = new ConfigurationManagerAttributes { Category = category.Ko, DispName = nameKo, Description = descKo, Order = order };
        _texts.Add(new Texts { Attributes = attributes, Category = category, NameKo = nameKo, NameEn = nameEn, DescKo = descKo, DescEn = descEn });
        var entry = config.Bind(section, key, defaultValue, new ConfigDescription(descKo, range, attributes));
        if (section != "Language")
        {
            ClientEntries.Add(new ClientEntry { Entry = entry, CategoryKo = category.Ko, CategoryEn = category.En, Order = order, NameKo = nameKo, NameEn = nameEn, BaseNameKo = baseKo, BaseNameEn = baseEn, DescKo = descKo, DescEn = descEn });
        }

        if (sendsToServer)
        {
            entry.SettingChanged += (_, _) =>
            {
                if (!_suppress)
                {
                    _dirtyAt = Now;
                }
            };
        }

        return entry;
    }

    private void Status(ConfigFile config, Cat category)
    {
        const string ko = "서버와 연결됐는지와 서버 메모리입니다. 이 페이지의 설정은 바꾸는 즉시(0.8초 뒤) 서버에 적용되고 서버의 config.json에도 저장됩니다.";
        const string en = "Whether the server is connected and its memory. Settings on this page apply on the server right away (0.8 s later) and are saved to its config.json.";
        var attributes = new ConfigurationManagerAttributes
        {
            Category = category.Ko,
            DispName = "서버 상태",
            Description = ko,
            Order = 100,
            HideDefaultButton = true,
            CustomDrawer = DrawStatus,
        };
        _texts.Add(new Texts { Attributes = attributes, Category = category, NameKo = "서버 상태", NameEn = "Server status", DescKo = ko, DescEn = en });
        config.Bind("Status", "Server", "", new ConfigDescription(ko, null, attributes));
    }

    /// <summary>Rewrites what F12 shows for the chosen language (F12 picks it up when reopened).</summary>
    private void ApplyLanguage()
    {
        En = _language.Value == LanguageEnglish;
        foreach (var t in _texts)
        {
            t.Attributes.Category = En ? t.Category.En : t.Category.Ko;
            t.Attributes.DispName = En ? t.NameEn : t.NameKo;
            t.Attributes.Description = En ? t.DescEn : t.DescKo;
        }
    }

    private void DrawStatus(ConfigEntryBase _)
    {
        GUILayout.BeginVertical();
        GUILayout.Label(StatusText);
        if (LastResult.Length > 0)
        {
            GUILayout.Label(LastResult);
        }

        if (GUILayout.Button(L("서버에서 다시 읽기", "Read again from the server"), GUILayout.ExpandWidth(false)))
        {
            RequestRefresh();
        }

        GUILayout.EndVertical();
    }

    internal void SetLanguage(string language) => _language.Value = language;

    internal void RequestRefresh() => _nextFetchAt = 0;

    internal bool Connected => _loaded && _error is null;

    /// <summary>Status lines in the current language (built when read, so a language switch shows at once).</summary>
    internal string StatusText => StatusTextIn(En);

    /// <summary>Status lines in a given language. 1.3.1: the web page picks its own language, so it asks for both
    /// (before, an English web page still showed this line in Korean when the game language was Korean).</summary>
    internal string StatusTextIn(bool en)
    {
        string T(string korean, string english) => en ? english : korean;
        return _error is not null
            ? _missing
                ? T("서버에 CompoundingPerf 서버 모드(2.2.0 이상)가 없습니다 — 이 F12 화면은 서버 모드와 같이 써야 합니다 (5분마다 다시 확인, '서버에서 다시 읽기'로 바로 확인)",
                    "The server has no CompoundingPerf server mod (2.2.0 or newer) — this F12 page needs it (checking again every 5 min; 'Read again from the server' checks now)")
                : T($"서버 연결 실패: {_error} — {RetrySeconds:0}초 뒤 다시 시도", $"could not reach the server: {_error} — retrying in {RetrySeconds:0} s")
            : _lastReply is null
                ? T("서버에 연결하는 중…", "connecting to the server…")
                : BuildStatus(_lastReply, en);
    }

    internal string LastResult => _lastResult;

    // ---------------------------------------------------------------- sync

    private double Now => _clock.Elapsed.TotalSeconds;

    /// <summary>Call every frame from the plugin's Update.</summary>
    public void Update()
    {
        while (_mainThread.TryDequeue(out var action))
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _log.LogError($"[F12] applying the server reply failed: {ex}");
            }
        }

        if (Volatile.Read(ref _inFlight) != 0)
        {
            return;
        }

        var now = Now;
        if (_loaded && _dirtyAt >= 0 && now - _dirtyAt >= DebounceSeconds)
        {
            _dirtyAt = -1;
            var json = JsonSerializer.Serialize(new { Server = ToServer(), Debug = ToDebug() });
            Run("POST", "/tushonka-cleaner/performance/config/set", json, isSet: true);
        }
        else if (now >= _nextFetchAt)
        {
            _nextFetchAt = now + RefreshSeconds;
            Run("GET", "/tushonka-cleaner/performance/config/get", null, isSet: false);
        }
    }

    private static readonly JsonSerializerOptions ReadOptions = new() { PropertyNameCaseInsensitive = true };

    private void Run(string method, string path, string? json, bool isSet)
    {
        Interlocked.Exchange(ref _inFlight, 1);
        ThreadPool.QueueUserWorkItem(_ =>
        {
            ServerSettingsResponse? reply = null;
            string? error = null;
            var missing = false;
            try
            {
                reply = JsonSerializer.Deserialize<ServerSettingsResponse>(ServerLink.Send(method, path, json), ReadOptions);
                if (reply is null || !reply.Ok)
                {
                    error = reply?.Error ?? L("빈 응답", "empty reply");
                }
            }
            catch (Exception ex)
            {
                missing = ex is System.Net.Http.HttpRequestException { StatusCode: System.Net.HttpStatusCode.NotFound };
                error = missing ? "no Tushonka Cleaner route on the server" : ex.Message;
            }

            _mainThread.Enqueue(() => OnReply(reply, error, isSet, missing));
            Interlocked.Exchange(ref _inFlight, 0);
        });
    }

    private void OnReply(ServerSettingsResponse? reply, string? error, bool isSet, bool missing)
    {
        if (error is not null || reply is null)
        {
            var retry = missing ? MissingModRetrySeconds : RetrySeconds;
            _error = error ?? "?";
            _missing = missing;
            _nextFetchAt = Now + retry;
            if (isSet)
            {
                // Keep the edit; it goes out again with the next attempt.
                _dirtyAt = Now + retry - DebounceSeconds;
            }

            // Once per outage, not every retry.
            if (!_warned || isSet)
            {
                _warned = true;
                _log.LogWarning($"[F12] {(isSet ? "sending settings" : "reading settings")} failed: {error} (retrying every {retry:0}s)");
            }

            return;
        }

        // A change made while this request was in flight is newer than the reply: keep it.
        if (_dirtyAt < 0)
        {
            FromServer(reply);
        }
        if (_setupPending) ApplyStage(ServerLevelPolicy.Get("off"));

        if (!_loaded || _warned)
        {
            _log.LogInfo($"[F12] connected to CompoundingPerf {reply.ServerVersion} on {ServerLink.BackendUrl} — settings loaded from the server");
        }

        _loaded = true;
        _warned = false;
        _error = null;
        _missing = false;
        _lastReply = reply;
        if (isSet)
        {
            _lastResult = string.IsNullOrEmpty(reply.Changes)
                ? L($"{DateTime.Now:HH:mm:ss} 바뀐 것 없음", $"{DateTime.Now:HH:mm:ss} nothing changed")
                : L($"{DateTime.Now:HH:mm:ss} 적용됨{(reply.Saved ? " · config.json 저장" : " · ⚠ config.json 저장 실패(재시작하면 원래대로)")}: {reply.Changes}",
                    $"{DateTime.Now:HH:mm:ss} applied{(reply.Saved ? " · saved to config.json" : " · ⚠ config.json NOT saved (reverts on restart)")}: {reply.Changes}");
            _log.LogInfo($"[F12] applied{(reply.Saved ? ", saved" : ", NOT saved")}: {reply.Changes}");
        }
    }

    private static string BuildStatus(ServerSettingsResponse reply, bool en)
    {
        string L(string korean, string english) => en ? english : korean;
        var sb = new StringBuilder();
        sb.Append(L($"연결됨 · 서버 모드 {reply.ServerVersion} · 서버 메모리 {reply.ProcessMb:N0} MB (GC 사용 {reply.CommittedMb:N0} MB)",
                    $"connected · server mod {reply.ServerVersion} · server memory {reply.ProcessMb:N0} MB (GC {reply.CommittedMb:N0} MB)"));
        if (!reply.MasterEnabled)
        {
            sb.Append(L("\n⚠ config.json의 MasterEnabled가 false — 패치가 설치되지 않아 아래 설정은 효과가 없습니다 (true로 바꾸고 서버 재시작)",
                        "\n⚠ MasterEnabled is false in config.json — no patches are installed, so these settings do nothing (set it to true and restart the server)"));
        }

        if (reply.DebugLogPath is not null)
        {
            sb.Append(L("\n디버그 로그: ", "\ndebug log: ")).Append(reply.DebugLogPath);
        }

        return sb.ToString();
    }

    // ---------------------------------------------------------------- mapping

    private ServerToggles ToServer() => new()
    {
        FastCompression = new FastCompressionOptions { Enabled = _s9Enabled.Value, Level = ToValue(_s9Level.Value, LevelLabels, LevelValues) },
    };

    private DebugOptions ToDebug() => new()
    {
        Enabled = _debugEnabled.Value,
        SummaryIntervalMinutes = _debugSummary.Value,
        SlowRequestMs = _debugSlowMs.Value,
        KeepFiles = _debugKeep.Value,
    };

    private void FromServer(ServerSettingsResponse reply)
    {
        _suppress = true;
        try
        {
            if (reply.Server is { } s)
            {
                Set(_s9Enabled, s.FastCompression.Enabled);
                Set(_s9Level, ToLabel(s.FastCompression.Level, LevelLabels, LevelValues));
            }

            if (reply.Debug is { } d)
            {
                Set(_debugEnabled, d.Enabled);
                Set(_debugSummary, d.SummaryIntervalMinutes);
                Set(_debugSlowMs, d.SlowRequestMs);
                Set(_debugKeep, d.KeepFiles);
            }
        }
        finally
        {
            _suppress = false;
        }
    }

    /// <summary>Server values may lie outside the slider range (hand-edited config.json);
    /// BepInEx clamps them on assignment, which would then read back as a change. Only
    /// assign when different, and never send these back (suppressed).</summary>
    private static void Set<T>(ConfigEntry<T> entry, T value)
    {
        if (!EqualityComparer<T>.Default.Equals(entry.Value, value))
        {
            entry.Value = value;
        }
    }

    private static string ToValue(string label, string[] labels, string[] values)
    {
        var i = Array.IndexOf(labels, label);
        return i >= 0 ? values[i] : values[0];
    }

    private static string ToLabel(string? value, string[] labels, string[] values)
    {
        for (var i = 0; i < values.Length; i++)
        {
            if (string.Equals(values[i], value, StringComparison.OrdinalIgnoreCase))
            {
                return labels[i];
            }
        }

        return labels[0];
    }
}
