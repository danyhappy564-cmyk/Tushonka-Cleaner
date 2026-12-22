using System.Globalization;
using System.Text;
using System.Text.Json;
using Tushonka.Cleaner.External;
using Tushonka.Cleaner.Server.Diagnostics;
using Tushonka.Cleaner.Server.Web;

namespace Tushonka.Cleaner.Server;

/// <summary>
/// 게임이 꺼져 있을 때의 SIC 페이지. 게임 쪽 웹 서버와 같은 HTML, CSS, JS 파일을 그대로 내보내고,
/// 그 파일들이 부르는 주소(api/settings, api/ui)만 게임 대신 응답합니다. 화면은 게임이 켜져 있을 때와 같습니다.
/// 게임 설정은 .cfg에 쓰고 게임을 켤 때 적용되며, 서버 설정은 서버에 바로 적용됩니다.
/// </summary>
internal sealed class OfflineSite
{
    private const string Auto = "자동 · Auto", Korean = "한국어", English = "English";

    private static readonly string[] LevelValues = ["Fastest", "Optimal", "SmallestSize", "NoCompression"];

    private static readonly Dictionary<string, string> MemoryModes = new()
    {
        ["game"] = "자동 정리 · Auto cleanup",
        ["check"] = "간단 확인 · Quick view",
        ["analysis"] = "집중 분석 · Deep analysis",
        ["leak"] = "누수 추적 · Leak hunt",
        ["off"] = "꺼짐 · Off",
    };

    private readonly PluginFiles _files;
    private readonly bool _en;

    public OfflineSite(PluginFiles files)
    {
        _files = files;
        var pref = files.Values.GetValueOrDefault("0. Mode|Language");
        _en = LanguagePolicy.Resolve(pref is Korean or English ? pref : null, null, CultureInfo.InstalledUICulture.Name) == "en";
    }

    private string L(string ko, string en) => _en ? en : ko;

    // ---------------------------------------------------------------- pages

    private SiteShell Site() => new(_en, false, typeof(OfflineSite).Assembly.GetName().Version!.ToString(3), JsonSerializer.Serialize(State()));

    /// <summary>주소에 맞는 화면. 모르는 주소면 null입니다.</summary>
    public string? Page(string path)
    {
        var site = Site();
        switch (path)
        {
            case "report":
                var latest = _files.Reports(1).FirstOrDefault();
                return latest is null ? site.Wrap("report", site.RecordTabs("report") + site.EmptyReport()) : site.WrapReport(File.ReadAllText(latest.FullName), "report", false);
            case "history":
                return site.Wrap("history", site.History(_files.Reports(15).Select(f =>
                    ("reports/" + Uri.EscapeDataString(f.Name), SiteShell.ReportStart(f.Name), f.LastWriteTime.ToString("yyyy-MM-dd HH:mm"), f.Length / 1024, false))));
            default:
                return site.Page(path);
        }
    }

    public string PastReport(string file) => Site().WrapReport(File.ReadAllText(file), "history", true);

    // ---------------------------------------------------------------- state and settings

    private string Value(string key, string fallback) => _files.Values.GetValueOrDefault(key) ?? fallback;

    private ServerStage CurrentStage()
    {
        var s = LiveConfig.Current.Server;
        return new ServerStage
        {
            S9 = s.FastCompression.Enabled,
            Compression = s.FastCompression.Level,
        };
    }

    /// <summary>게임의 BuildUiState와 같은 모양. gameRunning만 더 있습니다.</summary>
    public object State()
    {
        var preset = Value("0. Mode|Preset", MemoryModes["game"]);
        var language = Value("0. Mode|Language", Auto);
        return new
        {
            memoryMode = MemoryModes.FirstOrDefault(m => m.Value == preset).Key ?? "custom",
            serverLevel = ServerLevelPolicy.Detect(CurrentStage()),
            language = language == Korean ? "ko" : language == English ? "en" : "auto",
            resolvedLanguage = _en ? "en" : "ko",
            serverReady = true,
            serverConnected = true,
            serverStatus = L("서버 연결됨", "Server connected"),
            serverResult = "",
            memoryAvailable = true,
            onboardingDone = string.Equals(Value("Internal|Onboarding completed", "false"), "true", StringComparison.OrdinalIgnoreCase),
            gameRunning = false,
        };
    }

    private static bool OnServer(string key) => key.StartsWith("S9 ", StringComparison.Ordinal) || key.StartsWith("Debug|", StringComparison.Ordinal);

    private string CurrentValue(JsonElement entry)
    {
        var key = entry.GetProperty("key").GetString()!;
        if (!OnServer(key))
        {
            return Value(key, entry.GetProperty("def").GetString() ?? "");
        }

        var config = LiveConfig.Current;
        var v = SettingAccess.Get(config.Server, config.Debug, key);
        // 압축 수준은 게임 화면에서 이름표로 다룹니다.
        if (key == "S9 FastCompression|Level" && entry.TryGetProperty("opts", out var opts))
        {
            var i = Array.IndexOf(LevelValues, v);
            if (i >= 0 && i < opts.GetArrayLength()) return opts[i].GetString()!;
        }

        return v;
    }

    /// <summary>게임의 api/settings와 같은 모양으로 답합니다.</summary>
    public string SettingsJson()
    {
        var entries = _files.Catalog()?.GetProperty("entries").EnumerateArray().ToList()
                      ?? throw new InvalidOperationException(L("설정 목록을 읽지 못했습니다. 모드를 다시 설치해 주세요.", "Could not read the settings list. Please reinstall the mod."));
        var field = _en ? "En" : "Ko";
        var groups = entries
            .Select((e, i) => (e, i))
            .OrderBy(x => x.e.GetProperty("sortKey").GetString(), StringComparer.Ordinal)
            .ThenByDescending(x => x.e.GetProperty("order").GetInt32())
            .ThenBy(x => x.i)
            .Select(x => x.e)
            .GroupBy(e => e.GetProperty("sortKey").GetString())
            .Select(g => new Dictionary<string, object?>
            {
                ["cat"] = g.First().GetProperty("cat" + field).GetString(),
                ["items"] = g.Select(e =>
                {
                    var item = new Dictionary<string, object?>
                    {
                        ["key"] = e.GetProperty("key").GetString(),
                        ["name"] = e.GetProperty("name" + field).GetString(),
                        ["desc"] = e.GetProperty("desc" + field).GetString(),
                        ["type"] = e.GetProperty("type").GetString(),
                        ["v"] = CurrentValue(e),
                        ["def"] = e.GetProperty("def").GetString(),
                    };
                    foreach (var extra in new[] { "min", "max", "opts" })
                    {
                        if (e.TryGetProperty(extra, out var value)) item[extra] = value;
                    }

                    return item;
                }).ToList(),
            }).ToList();
        return JsonSerializer.Serialize(new { groups, state = State() });
    }

    /// <summary>게임의 api/external과 같은 모양.</summary>
    public string ExternalJson() => ExternalReport.ToJson(_files.External?.Read() ?? [], !_en);

    public string SetExternal(string mod, string section, string key, string value)
    {
        try
        {
            return JsonSerializer.Serialize(new { ok = true, v = (_files.External ?? throw new FormatException("BepInEx folder not found")).Write(mod, section, key, value) });
        }
        catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            return JsonSerializer.Serialize(new { ok = false, error = ex.Message });
        }
    }

    public string Set(string key, string value)
    {
        var entry = _files.Catalog()?.GetProperty("entries").EnumerateArray()
            .FirstOrDefault(e => e.GetProperty("key").GetString() == key);
        if (entry is null || entry.Value.ValueKind == JsonValueKind.Undefined)
        {
            return JsonSerializer.Serialize(new { ok = false, error = L("모르는 설정입니다.", "Unknown setting.") });
        }

        try
        {
            if (OnServer(key))
            {
                var stored = value;
                if (key == "S9 FastCompression|Level" && entry.Value.TryGetProperty("opts", out var opts))
                {
                    var labels = opts.EnumerateArray().Select(o => o.GetString()).ToList();
                    var i = labels.IndexOf(value);
                    if (i >= 0) stored = LevelValues[i];
                }

                var config = LiveConfig.Current;
                var (server, debug) = SettingAccess.Set(config.Server, config.Debug, key, stored);
                LiveConfig.Update(server, debug);
                return JsonSerializer.Serialize(new { ok = true, v = CurrentValue(entry.Value) });
            }

            return JsonSerializer.Serialize(new { ok = true, v = _files.Write(entry.Value, value) });
        }
        catch (Exception ex) when (ex is FormatException or IOException or UnauthorizedAccessException)
        {
            return JsonSerializer.Serialize(new { ok = false, error = ex.Message });
        }
    }

    /// <summary>게임의 api/ui와 같은 일을 합니다. 메모리 모드는 게임이 시작할 때 파일 값을 보고 적용합니다.</summary>
    public string ApplyUi(string key, string value)
    {
        switch (key)
        {
            case "memoryMode":
                if (!MemoryModes.TryGetValue(value, out var preset)) throw new FormatException("unknown mode");
                _files.WriteRaw("0. Mode", "Preset", preset);
                break;
            case "serverLevel":
                ApplyServerStage(ServerLevelPolicy.Get(value));
                break;
            case "quick":
                var on = value == "recommended";
                _files.WriteRaw("0. Mode", "Preset", MemoryModes[on ? "game" : "off"]);
                if (on)
                {
                    _files.WriteRaw("1. Auto GC", "Growth trigger (GB)", "1.5");
                    _files.WriteRaw("1. Auto GC", "Work per frame (ms)", "2");
                }

                _files.WriteRaw("Internal", "Onboarding completed", "true");
                ApplyServerStage(ServerLevelPolicy.Get(on ? "recommended" : "off"));
                break;
            case "feature":
                // 빠른 설정의 '기능 고르기'(memory/on 등). 게임의 같은 처리와 맞춥니다.
                var parts = (value ?? "").Split('/');
                if (parts.Length != 2 || (parts[1] != "on" && parts[1] != "off")) throw new FormatException("unknown feature value");
                var featureOn = parts[1] == "on";
                if (parts[0] == "memory")
                {
                    _files.WriteRaw("0. Mode", "Preset", MemoryModes[featureOn ? "game" : "off"]);
                    if (featureOn)
                    {
                        _files.WriteRaw("1. Auto GC", "Growth trigger (GB)", "1.5");
                        _files.WriteRaw("1. Auto GC", "Work per frame (ms)", "2");
                    }
                }
                else if (parts[0] == "server") ApplyServerStage(ServerLevelPolicy.Get(featureOn ? "recommended" : "off"));
                else throw new FormatException("unknown feature");
                break;
            default:
                throw new FormatException("unknown setting");
        }

        return JsonSerializer.Serialize(new { ok = true, state = State() });
    }

    private void ApplyServerStage(ServerStage stage)
    {
        var config = LiveConfig.Current;
        var server = config.Server with
        {
            FastCompression = config.Server.FastCompression with { Enabled = stage.S9, Level = stage.Compression },
        };
        LiveConfig.Update(server, config.Debug);
    }
}
