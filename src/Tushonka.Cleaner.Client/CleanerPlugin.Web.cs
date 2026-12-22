using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using BepInEx.Configuration;
using UnityEngine;

using Tushonka.Cleaner.Client.External;
using Tushonka.Cleaner.External;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// The browser side (18. Web page): http://127.0.0.1:6977/ shows a live view, the session report with the raid in
    /// progress, and every F12 setting (changes apply at once). <see cref="WebServer"/> answers on its own thread;
    /// everything here that reads or changes game state runs on the main thread through <see cref="OnMain{T}"/>.
    /// </summary>
    public partial class CleanerPlugin
    {
        private const int WebHistoryPoints = 300; // 10 minutes at one point per 2 s
        private const int MainThreadTimeoutMs = 5000;

        private WebServer _web;
        private string _launcherPageUrl;
        private readonly List<float[]> _webHistory = new List<float[]>(); // time, game commit GB, system free GB, server GB (-1), fps
        private float _webNextSample;
        private float _webRestartAt = -1f;
        private int _webLivePending; // 1 while a live update waits for the main thread (a long load screen must not pile them up)

        private void StartWebServer()
        {
            _web = new WebServer(Logger, HandleWeb);
            _launcherPageUrl = LauncherPageUrl;
            EventHandler restart = (_, __) => _webRestartAt = Time.realtimeSinceStartup + 0.5f; // after the reply has gone out
            _webEnabled.SettingChanged += restart;
            _webPort.SettingChanged += restart;
            _webLan.SettingChanged += restart;
            if (_webEnabled.Value)
            {
                _web.Start(_webPort.Value, _webLan.Value, SptServerPort);
            }
        }

        /// <summary>Once a second (main thread): pending restarts and the 10-minute history behind the live charts.</summary>
        private void TickWeb(float now)
        {
            SyncCompoundingPerfLanguage(now);
            if (_webRestartAt >= 0f && now >= _webRestartAt)
            {
                _webRestartAt = -1f;
                _web.Stop();
                if (_webEnabled.Value)
                {
                    _web.Start(_webPort.Value, _webLan.Value, SptServerPort);
                }
            }

            if (!_web.Running || now < _webNextSample)
            {
                return;
            }

            _webNextSample = now + 2f;
            _webHistory.Add(new[]
            {
                now,
                (float)(_snapshot.PrivateBytes / MemoryStats.BytesPerGb),
                (float)(_snapshot.SystemAvailable / MemoryStats.BytesPerGb),
                _serverEnabled.Value && _server.PrivateBytes > 0 ? (float)(_server.PrivateBytes / MemoryStats.BytesPerGb) : -1f,
                _frames.CurrentFps,
            });
            if (_webHistory.Count > WebHistoryPoints)
            {
                _webHistory.RemoveAt(0);
            }
        }

        /// <summary>The SPT server address from the game's <c>-config={"BackendUrl":...}</c> launch argument (null if absent).</summary>
        private static readonly string s_backendUrl = FindBackendUrl();

        private static string FindBackendUrl()
        {
            return Performance.ServerLink.BackendUrl;
        }

        /// <summary>The SPT server's port (6969 unless the launch argument says otherwise); the page never uses it.</summary>
        private static int SptServerPort => Uri.TryCreate(s_backendUrl, UriKind.Absolute, out Uri uri) ? uri.Port : 6969;

        /// <summary>The launcher mod page address when the optional server part is installed, else null.</summary>
        private static string LauncherPageUrl
        {
            get
            {
                string dll = Path.Combine(BepInEx.Paths.GameRootPath, "SPT_Runtime", "user", "mods", "Tushonka-Cleaner", "Tushonka.Cleaner.Server.dll");
                return File.Exists(dll) ? (s_backendUrl ?? "https://127.0.0.1:6969") + "/tushonka-cleaner/" : null;
            }
        }

        private void OpenWebPage()
        {
            if (!_web.Running)
            {
                Notify(Loc.L("웹 페이지가 꺼져 있습니다 — '18. 웹 페이지'에서 켜세요. ", "The web page is off — turn it on in '18. Web page'. ") + _web.Status, false);
                return;
            }

            Application.OpenURL(_web.Url);
        }

        /// <summary>
        /// Writes BepInEx\RamCleaner\settings-catalog.json: every web setting with its names and descriptions in both
        /// languages, type, range and default (no values). While the game is closed the server answers the same page's
        /// api/settings from this list, so SIC looks the same with the game on or off. The build carries a copy for a
        /// fresh install (src\Tushonka.Cleaner.Server\MemoryWeb\settings-catalog.json).
        /// </summary>
        private void ExportSettingsCatalog()
        {
            try
            {
                var rows = new List<string>();
                string Row(ConfigEntryBase entry, string sortKey, string catKo, string catEn, string nameKo, string nameEn, string descKo, string descEn, int order)
                {
                    Type type = entry.SettingType;
                    string kind = type == typeof(bool) ? "bool" : type == typeof(int) ? "int" : type == typeof(float) ? "float" : "text";
                    string extra = string.Empty;
                    switch (entry.Description.AcceptableValues)
                    {
                        case AcceptableValueRange<int> ints:
                            extra = ",\"min\":" + ints.MinValue + ",\"max\":" + ints.MaxValue;
                            break;
                        case AcceptableValueRange<float> floats:
                            extra = ",\"min\":" + WebServer.Num(floats.MinValue) + ",\"max\":" + WebServer.Num(floats.MaxValue);
                            break;
                        case AcceptableValueList<string> list:
                            kind = "list";
                            extra = ",\"opts\":[" + string.Join(",", list.AcceptableValues.Select(WebServer.Str)) + "]";
                            break;
                    }
                    if (type.IsEnum)
                    {
                        kind = "list";
                        extra = ",\"opts\":[" + string.Join(",", Enum.GetNames(type).Select(WebServer.Str)) + "]";
                    }

                    return "{\"key\":" + WebServer.Str(entry.Definition.Section + "|" + entry.Definition.Key) + ",\"sortKey\":" + WebServer.Str(sortKey) +
                           ",\"catKo\":" + WebServer.Str(CleanUiText(catKo)) + ",\"catEn\":" + WebServer.Str(CleanUiText(catEn)) +
                           ",\"nameKo\":" + WebServer.Str(CleanUiText(nameKo)) + ",\"nameEn\":" + WebServer.Str(CleanUiText(nameEn)) +
                           ",\"descKo\":" + WebServer.Str(CleanUiText(descKo)) + ",\"descEn\":" + WebServer.Str(CleanUiText(descEn)) +
                           ",\"order\":" + order + ",\"type\":\"" + kind + "\",\"def\":" + WebServer.Str(TomlTypeConverter.ConvertToString(entry.DefaultValue, type)) + extra + "}";
                }

                foreach (LocalizedEntry e in _localized)
                {
                    if (e.Entry == null || e.Attributes.CustomDrawer != null) continue;
                    Loc.Settings.TryGetValue(e.Key, out string[] english);
                    rows.Add(Row(e.Entry, e.CategoryKo, e.CategoryKo, Loc.Categories.TryGetValue(e.CategoryKo, out string c) ? c : e.CategoryKo,
                        e.NameKo, english?[0] ?? e.NameKo, e.DescriptionKo, english?[1] ?? e.DescriptionKo, e.Attributes.Order ?? 0));
                }

                if (Performance.ServerSettingsMenu.Instance != null)
                {
                    foreach (var c in Performance.ServerSettingsMenu.Instance.ClientEntries)
                    {
                        rows.Add(Row(c.Entry, c.CategoryKo.Length >= 3 ? c.CategoryKo.Substring(0, 3) : c.CategoryKo, c.CategoryKo, c.CategoryEn, c.BaseNameKo, c.BaseNameEn, c.DescKo, c.DescEn, c.Order));
                    }
                }

                string json = "{\"version\":" +WebServer.Str(typeof(CleanerPlugin).Assembly.GetName().Version.ToString(3)) +
                              ",\"configFile\":" + WebServer.Str(System.IO.Path.GetFileName(Config.ConfigFilePath)) + ",\"entries\":[" + string.Join(",\n", rows) + "]}";
                string directory = System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, "RamCleaner");
                Directory.CreateDirectory(directory);
                File.WriteAllText(System.IO.Path.Combine(directory, "settings-catalog.json"), json, new UTF8Encoding(false));
            }
            catch (Exception ex)
            {
                Logger.LogWarning($"[web] could not write the settings list for the server page: {ex.Message}");
            }
        }

        private int _mainThreadId;

        /// <summary>Runs <paramref name="work"/> in Update and waits for it (web thread). Throws on timeout.</summary>
        private T OnMain<T>(Func<T> work)
        {
            if (Environment.CurrentManagedThreadId == _mainThreadId)
            {
                return work(); // already there: queueing would wait for ourselves and freeze the game until the timeout
            }

            T result = default(T);
            Exception error = null;
            var done = new ManualResetEvent(false); // not disposed: a late Set after a timeout must not throw in Update
            _mainThread.Enqueue(() =>
            {
                try
                {
                    result = work();
                }
                catch (Exception ex)
                {
                    error = ex;
                }
                finally
                {
                    done.Set();
                }
            });

            if (!done.WaitOne(MainThreadTimeoutMs))
            {
                throw new TimeoutException(Loc.L("게임이 응답하지 않습니다 (로딩 중이면 잠시 뒤 다시 시도)", "the game did not answer (if it is loading, try again in a moment)"));
            }

            if (error != null)
            {
                throw new InvalidOperationException(error.Message, error);
            }

            return result;
        }

        // ---------------------------------------------------------------- routing (web thread)

        private TinyHttp.Response HandleWeb(string method, string path, string body)
        {
            bool post = method == "POST";
            try
            {
                switch (path)
                {
                    case "/report":
                        return new TinyHttp.Response { Body = OnMain(ReportPage) };
                    case "/history":
                        return new TinyHttp.Response { Body = HistoryPage() };
                    case "/api/live":
                        if (Interlocked.Exchange(ref _webLivePending, 1) == 1)
                        {
                            return TinyHttp.Response.Json("{\"busy\":true}", 503);
                        }

                        return TinyHttp.Response.Json(OnMain(() =>
                        {
                            try
                            {
                                return BuildLiveJson();
                            }
                            finally
                            {
                                Interlocked.Exchange(ref _webLivePending, 0);
                            }
                        }));
                    case "/api/settings":
                        string key = WebServer.Form(body, "key");
                        string value = WebServer.Form(body, "value");
                        return TinyHttp.Response.Json(post ? OnMain(() => ApplyWebSetting(key, value)) : OnMain(BuildSettingsJson));
                    case "/server":
                        return new TinyHttp.Response { Status = 302, Location = "settings" };
                    case "/api/ui":
                        return post ? TinyHttp.Response.Json(OnMain(() => ApplyUiSetting(WebServer.Form(body, "key"), WebServer.Form(body, "value")))) : TinyHttp.Response.Json(OnMain(BuildUiState));
                    case "/api/cp/settings":
                        string cpKey = WebServer.Form(body, "key");
                        string cpValue = WebServer.Form(body, "value");
                        return TinyHttp.Response.Json(post ? OnMain(() => ApplyCompoundingPerfSetting(cpKey, cpValue)) : OnMain(BuildCompoundingPerfSettingsJson));
                    case "/api/cp/status":
                        return TinyHttp.Response.Json(OnMain(() => BuildCompoundingPerfStatusJson(post)));
                    case "/api/external":
                        string externalMod = WebServer.Form(body, "mod"), externalSection = WebServer.Form(body, "section"), externalKey = WebServer.Form(body, "key"), externalValue = WebServer.Form(body, "value");
                        return TinyHttp.Response.Json(OnMain(() => post
                            ? WriteExternal(externalMod, externalSection, externalKey, externalValue)
                            : ExternalReport.ToJson(ExternalModBridge.ReadAll(), !Loc.En)));
                    case "/api/action":
                        string name = WebServer.Form(body, "name");
                        return post ? TinyHttp.Response.Json(OnMain(() => RunWebAction(name))) : null;
                    case "/favicon.ico":
                        return new TinyHttp.Response { Status = 204, ContentType = "image/x-icon" };
                    default:
                        if (path.StartsWith("/reports/", StringComparison.Ordinal)) return PastReport(path.Substring("/reports/".Length));
                        string page = path.StartsWith("/api/", StringComparison.Ordinal) ? null : OnMain(Site).Page(path.TrimStart('/'));
                        return page == null ? null : new TinyHttp.Response { Body = page };
                }
            }
            catch (Exception ex)
            {
                string message = ex is InvalidOperationException && ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return path.StartsWith("/api/", StringComparison.Ordinal)
                    ? TinyHttp.Response.Json("{\"error\":" + WebServer.Str(message) + "}", 503)
                    : new TinyHttp.Response { Status = 503, Body = new SiteShell(Loc.En, true, PluginVersion, "{}").Wrap("error", "<section class=\"card empty\"><p>" + WebUtility.HtmlEncode(message) + "</p></section>") };
            }
        }

        // ---------------------------------------------------------------- pages

        private static string PluginVersion => typeof(CleanerPlugin).Assembly.GetName().Version.ToString(3);

        /// <summary>메인 스레드: 지금 상태를 담은 페이지 틀.</summary>
        private SiteShell Site() => new SiteShell(Loc.En, true, PluginVersion, BuildUiState());

        /// <summary>Main thread: the session report including the raid in progress.</summary>
        private string ReportPage()
        {
            if (_heavyEnabled.Value)
            {
                _sessionReport.SetHeavy(_heavy.TopMods(10), _heavy.TopBundles(15));
            }

            float now = Time.realtimeSinceStartup;
            string html = _sessionReport.BuildLive(r => FillSessionRaid(r, CurrentSuspects(), _raidStartedAt >= 0f ? (now - _raidStartedAt) / 60.0 : 0.0));
            if (!_sessionReportEnabled.Value)
            {
                html = html.Replace("<h1>", "<p class=\"alert\">" + WebUtility.HtmlEncode(Loc.L("이 메모리 모드에서는 레이드 그래프를 기록하지 않습니다.",
                    "This memory mode does not record raid charts.")) + "</p><h1>");
            }

            return Site().WrapReport(html, "report", false, ReportToolbar(), "<script>" + SiteShell.Asset("report.js") + "</script>");
        }

        /// <summary>Auto refresh switch above the report (report.js).</summary>
        private static string ReportToolbar()
        {
            return "<div id=\"auto\" data-keep><label class=\"check\"><input type=\"checkbox\" id=\"autoOn\" checked>" +
                   WebUtility.HtmlEncode(Loc.L("자동 새로고침 (레이드 중 10초마다)", "Auto refresh (every 10 s in raid)")) +
                   "</label><span id=\"autoMsg\" role=\"status\"></span></div>";
        }

        /// <summary>
        /// Web thread (files only): the saved session reports, newest first. Each one is written after every finished
        /// raid, so the raids of earlier game sessions stay readable after a restart.
        /// </summary>
        private string HistoryPage()
        {
            FileInfo[] files = Directory.Exists(_sessionReport.Directory)
                ? new DirectoryInfo(_sessionReport.Directory).GetFiles("RamCleaner-report-*.html").OrderByDescending(f => f.Name, StringComparer.Ordinal).ToArray()
                : new FileInfo[0];
            string current = Path.GetFileName(_sessionReport.FilePath);
            SiteShell site = OnMain(Site);
            return site.Wrap("history", site.History(files.Select(f => (f.Name == current ? "report" : "reports/" + Uri.EscapeDataString(f.Name),
                SiteShell.ReportStart(f.Name), f.LastWriteTime.ToString("yyyy-MM-dd HH:mm"), f.Length / 1024, f.Name == current))));
        }

        /// <summary>Web thread: one saved report with the nav bar added (null = not one of ours).</summary>
        private TinyHttp.Response PastReport(string name)
        {
            name = Uri.UnescapeDataString(name);
            string file = Path.Combine(_sessionReport.Directory, name);
            if (Path.GetFileName(name) != name || !name.StartsWith("RamCleaner-report-", StringComparison.Ordinal) ||
                !name.EndsWith(".html", StringComparison.Ordinal) || !File.Exists(file))
            {
                return null;
            }

            string html;
            using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            {
                html = reader.ReadToEnd();
            }

            return new TinyHttp.Response { Body = CleanUiText(OnMain(Site).WrapReport(html, "history", true)) };
        }

        // ---------------------------------------------------------------- live data (main thread)

        private string BuildLiveJson()
        {
            float now = Time.realtimeSinceStartup;
            MemorySnapshot s = _snapshot;
            bool inRaid = _inGame && _raidStartedAt >= 0f;
            var tiles = new List<string>();

            void Tile(string label, string value, string note, int level, string group = "play") =>
                tiles.Add("{\"g\":\"" + group + "\",\"k\":" + WebServer.Str(label) + ",\"v\":" + WebServer.Str(value) + ",\"n\":" + WebServer.Str(note ?? string.Empty) + ",\"lv\":" + level + "}");

            Tile("FPS", _frames.CurrentFps.ToString("0"),
                _frames.Frames > 0
                    ? Loc.L($"레이드 평균 {_frames.AverageFps:0} · 1% 저점 {_frames.OnePercentLowFps():0}", $"raid average {_frames.AverageFps:0} · 1% low {_frames.OnePercentLowFps():0}")
                    : Loc.L("평균은 레이드 중에 계산", "averages are worked out in raid"), 0);

            if (_hitchEnabled.Value)
            {
                Tile(Loc.L("끊김 (이번 레이드)", "Stutters (this raid)"), _hitch.Count.ToString(),
                    _hitch.Count > 0 ? Loc.L($"최대 {_hitch.MaxMs:0} ms · 그중 이 모드 {_hitch.Ours}회", $"worst {_hitch.MaxMs:0} ms · {_hitch.Ours} by this mod") : Loc.L("없음", "none"),
                    _hitch.Suspect != null ? 1 : 0);
            }

            if (s.CommitLimit > 0)
            {
                long floor = CommitFloor(s);
                Tile(Loc.L("튕김 한도까지 여유", "Room before a crash"), MemoryStats.Gb(s.CommitAvailable) + " GB",
                    Loc.L($"한도 {MemoryStats.Gb(s.CommitLimit)} GB · 경고선 {MemoryStats.Gb(floor)} GB", $"limit {MemoryStats.Gb(s.CommitLimit)} GB · warning line {MemoryStats.Gb(floor)} GB"),
                    s.CommitAvailable < floor ? 2 : s.CommitAvailable < floor * 2 ? 1 : 0);
            }

            if (_forecastEnabled.Value)
            {
                if (inRaid)
                {
                    double m = _forecast.MinutesLeft;
                    string value = double.IsNaN(m) ? "-" : m >= 600 ? Loc.L("10시간+", "10 h+") : m >= 120 ? Loc.L($"{m / 60:0.0}시간", $"{m / 60:0.0} h") : Loc.L($"{m:0}분", $"{m:0} min");
                    string note = double.IsNaN(m)
                        ? _forecast.DescribeRunway(RecentPerDeathMb(), s.CommitAvailable, CommitFloor(s)) ?? Loc.L("레이드 3분 뒤부터 계산", "worked out from 3 min into the raid")
                        : (_forecast.Limit == "RAM" ? Loc.L("RAM 부족(끊김 시작)까지", "until low RAM (stutter starts)") : Loc.L("커밋 한도(튕김)까지", "until the commit limit (crash)")) +
                          Loc.L($" · 분당 -{_forecast.DropMbPerMin:0}MB", $" · -{_forecast.DropMbPerMin:0} MB/min");
                    Tile(Loc.L("여유 예상", "Time left"), value, note, !double.IsNaN(m) && m < _forecastWarnMinutes.Value ? 2 : !double.IsNaN(m) && m < _forecastWarnMinutes.Value * 2 ? 1 : 0);
                }

                int left = _forecast.RaidsLeft;
                Tile(Loc.L("재시작 판단", "Restart advice"),
                    left == 0 ? Loc.L("지금 재시작", "restart now") : left == 1 ? Loc.L("다음 판 뒤", "after next raid") : left > 1 ? Loc.L($"약 {left}판 더", $"~{left} more raids") : "-",
                    _forecast.RestartText, left == 0 ? 2 : left == 1 ? 1 : 0);
            }

            Tile(Loc.L("게임 전체", "Whole game"), MemoryStats.Gb(s.PrivateBytes) + " GB",
                Loc.L($"지금 RAM에 올라온 양 {MemoryStats.Gb(s.WorkingSet)} GB", $"{MemoryStats.Gb(s.WorkingSet)} GB of it in RAM now"), 0, "mem");
            Tile(Loc.L("게임 데이터", "Game data"), MemoryStats.Gb(s.GameUsed) + " GB",
                Loc.L($"게임이 스스로 비우는 곳 · 잡아 둔 공간 {MemoryStats.Gb(s.GameHeap)} GB", $"the game frees this by itself · {MemoryStats.Gb(s.GameHeap)} GB reserved"), 0, "mem");
            Tile(Loc.L("모드 데이터", "Mod data"), $"{s.ModManaged / 1048576.0:0} MB",
                Loc.L("설치한 모드들이 만든 것의 합계", "everything your mods created"), 0, "mem");

            if (s.SystemTotal > 0)
            {
                float pct = s.SystemAvailablePercent;
                Tile(Loc.L("시스템 여유 RAM", "System free RAM"), MemoryStats.Gb(s.SystemAvailable) + " GB",
                    Loc.L($"전체 {MemoryStats.Gb(s.SystemTotal)} GB 중 {pct:0}%", $"{pct:0}% of {MemoryStats.Gb(s.SystemTotal)} GB"), pct < 7 ? 2 : pct < 15 ? 1 : 0, "mem");
            }

            if (_vram.Dedicated >= 0)
            {
                string cards = _vram.CardSummary();
                Tile(Loc.L("VGA 메모리", "VRAM"), MemoryStats.Gb(_vram.Dedicated) + " GB",
                    Loc.L($"그래픽카드 {SystemInfo.graphicsMemorySize / 1024f:0.0} GB · 공유 {MemoryStats.Gb(_vram.Shared)} GB", $"graphics card {SystemInfo.graphicsMemorySize / 1024f:0.0} GB · shared {MemoryStats.Gb(_vram.Shared)} GB") +
                    (cards.Length > 0 ? " · " + cards : string.Empty), 0, "mem");
            }

            if (_serverEnabled.Value)
            {
                Tile(Loc.L("SPT 서버 메모리", "SPT server memory"), _server.Found ? MemoryStats.Gb(_server.PrivateBytes) + " GB" : "-",
                    _server.Found ? Loc.L($"실제 RAM {MemoryStats.Gb(_server.WorkingSet)} GB · {_server.ProcessName}", $"RAM in use {MemoryStats.Gb(_server.WorkingSet)} GB · {_server.ProcessName}")
                                  : Loc.L("프로세스를 찾는 중 (30초마다)", "looking for the process (every 30 s)"), 0, "mem");
            }

            var alerts = new List<string>(CurrentSuspects());
            if (inRaid && _forecastEnabled.Value && !double.IsNaN(_forecast.MinutesLeft) && _forecast.MinutesLeft < _forecastWarnMinutes.Value)
            {
                alerts.Insert(0, Loc.L("메모리 여유 부족 예상 — 이번 레이드를 마무리하는 걸 권장합니다.", "Memory is running low — consider wrapping up this raid."));
            }

            var json = new StringBuilder(16 * 1024);
            string where = inRaid
                ? Loc.L($"레이드 중 — {_map ?? "?"} {(now - _raidStartedAt) / 60f:0}분째", $"in raid — {_map ?? "?"}, {(now - _raidStartedAt) / 60f:0} min")
                : _inGame ? Loc.L("레이드 로딩·시작 대기", "raid loading / waiting to start") : Loc.L("메뉴·은신처", "menu / hideout");
            json.Append("{\"sub\":").Append(WebServer.Str(Loc.L($"{where} · {DateTime.Now:HH:mm:ss} 갱신", $"{where} · updated {DateTime.Now:HH:mm:ss}")));
            json.Append(",\"state\":").Append(BuildUiState());
            json.Append(",\"raidFreedGb\":").Append(WebServer.Num((_raidFreedGc + _raidFreedAssets) / MemoryStats.BytesPerGb));
            json.Append(",\"inRaid\":").Append(WebServer.Bool(inRaid));
            json.Append(",\"tiles\":[").Append(string.Join(",", tiles)).Append(']');
            json.Append(",\"alerts\":[").Append(string.Join(",", alerts.Select(WebServer.Str))).Append(']');
            json.Append(",\"suspects\":[").Append(string.Join(",", CurrentSuspects().Select(WebServer.Str))).Append(']');
            AppendHistory(json, now);

            if (_hitchEnabled.Value)
            {
                List<KeyValuePair<string, KeyValuePair<int, float>>> causes = _hitch.Causes();
                int most = causes.Count > 0 ? Math.Max(1, causes.Max(c => c.Value.Key)) : 1;
                AppendBars(json, "hitch", causes.Take(8).Select(c => Bar(c.Key, c.Value.Key / (double)most,
                    Loc.L($"{c.Value.Key}회 · 최대 {c.Value.Value:0}ms", $"{c.Value.Key}x · worst {c.Value.Value:0} ms"),
                    c.Key == HitchMonitor.CauseGame ? "gray" : null)));
            }

            if (_profilerEnabled.Value && _profiler.LastResultTime >= 0f)
            {
                double most = _profiler.LastResult.Select(x => (double)x.Value).Append(_profiler.OwnMs).Append(0.01).Max();
                AppendBars(json, "mods", _profiler.LastResult.Take(8).Select(x => Bar(x.Key, x.Value / most, x.Value.ToString("0.00") + " ms",
                    _profiler.Suspect != null && _profiler.Suspect.Contains(x.Key) ? "bad" : null))
                    .Append(Bar(Loc.L("Tushonka Cleaner (이 모드)", "Tushonka Cleaner (this mod)"), _profiler.OwnMs / most, _profiler.OwnMs.ToString("0.00") + " ms", "gray")));
            }

            if (_profilerEnabled.Value && _profiler.LastAlloc.Count > 0)
            {
                double most = Math.Max(0.01, _profiler.LastAlloc.Max(x => x.Value));
                AppendBars(json, "alloc", _profiler.LastAlloc.Take(8).Select(x => Bar(x.Key, x.Value / most, x.Value.ToString("0") + Loc.L(" MB/분", " MB/min"),
                    _profiler.AllocSuspect != null && _profiler.AllocSuspect.Contains(x.Key) ? "bad" : null)));
            }

            if (_heavyEnabled.Value)
            {
                List<HeavyItemTracker.Stat> heavy = _heavy.TopMods(8);
                double most = heavy.Count > 0 ? Math.Max(1, heavy.Max(x => x.Mb)) : 1;
                AppendBars(json, "heavy", heavy.Select(x => Bar(x.Mod, x.Mb / most,
                    Loc.L($"{x.Mb:0}MB · 번들 {x.Count}개", $"{x.Mb:0} MB · {x.Count} bundles") + (x.Overlapped > 0 ? Loc.L($" (겹침 {x.Overlapped})", $" ({x.Overlapped} overlapped)") : string.Empty), null)));
            }

            json.Append(",\"status\":").Append(WebServer.Str(CleanUiText(_statusText)));
            return json.Append('}').ToString();
        }

        private static string Bar(string label, double share, string value, string cls) =>
            "{\"l\":" + WebServer.Str(label) + ",\"s\":" + WebServer.Num(share) + ",\"v\":" + WebServer.Str(value) + (cls != null ? ",\"c\":" + WebServer.Str(cls) : string.Empty) + "}";

        private static void AppendBars(StringBuilder json, string name, IEnumerable<string> bars)
        {
            json.Append(",\"").Append(name).Append("\":[").Append(string.Join(",", bars)).Append(']');
        }

        /// <summary>The two live charts in the same shape the session report's charts use (window.rcChart).</summary>
        private void AppendHistory(StringBuilder json, float now)
        {
            string x = string.Join(",", _webHistory.Select(p => WebServer.Num((p[0] - now) / 60.0, "0.##")));
            string Series(string name, int slot, Func<float[], double> value) =>
                "{\"name\":" + WebServer.Str(name) + ",\"slot\":" + slot + ",\"v\":[" + string.Join(",", _webHistory.Select(p => WebServer.Num(value(p), "0.###"))) + "]}";
            string Chart(string unit, params string[] series) =>
                "{\"unit\":" + WebServer.Str(unit) + ",\"raid\":false,\"pre\":\"\",\"suf\":" + WebServer.Str(Loc.L("분", " min")) +
                ",\"x\":[" + x + "],\"series\":[" + string.Join(",", series) + "]}";

            var memory = new List<string>
            {
                Series(Loc.L("게임 커밋", "game commit"), 1, p => p[1]),
                Series(Loc.L("시스템 여유 RAM", "system free RAM"), 2, p => p[2]),
            };
            if (_webHistory.Any(p => p[3] > 0))
            {
                memory.Add(Series(Loc.L("SPT 서버", "SPT server"), 3, p => p[3] > 0 ? p[3] : double.NaN));
            }

            json.Append(",\"mem\":").Append(Chart("GB", memory.ToArray()));
            json.Append(",\"fps\":").Append(Chart("fps", Series("FPS", 1, p => p[4])));

            double utc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d;
            double span = _webHistory.Count > 0 ? now - _webHistory[0][0] : 0;
            json.Append(",\"marks\":").Append(MarksJson(utc - span, utc, utc));
        }

        /// <summary>그 사이에 바꾼 설정. x는 <paramref name="origin"/>에서 몇 분 떨어졌는지(그래프 가로축과 같음).</summary>
        internal static string MarksJson(double from, double to, double origin) =>
            "[" + string.Join(",", ExternalModBridge.Marks.Between(from, to).Select(m =>
            {
                ExternalMod mod = ExternalMod.All.FirstOrDefault(x => x.Id == m.Mod) ?? new ExternalMod { Id = m.Mod, Name = m.Mod };
                string[] key = m.Key.Split(new[] { '|' }, 2);
                var setting = new ExternalSetting { Section = key[0], Key = key[key.Length - 1], Name = key[key.Length - 1] };
                if (!Loc.En) setting = ExternalTexts.Korean.Apply(mod, setting);
                return "{\"x\":" + WebServer.Num((m.AtSec - origin) / 60.0, "0.##") + ",\"mod\":" + WebServer.Str(mod.Name) + ",\"name\":" + WebServer.Str(setting.Name) +
                       ",\"from\":" + WebServer.Str(m.From) + ",\"to\":" + WebServer.Str(m.To) + "}";
            })) + "]";

        private string PresetShortName()
        {
            return PresetName(_preset.Value) + (_preset.Value == PresetCustom && _diagMode.Value ? Loc.L(" + 원인 추적", " + diagnostics") : string.Empty);
        }

        /// <summary>A mode's name in the current language (the stored value carries both).</summary>
        private static string PresetName(string preset)
        {
            switch (preset)
            {
                case PresetAuto: return Loc.L("평소", "Everyday");
                case PresetQuick: return Loc.L("간단 확인", "Quick view");
                case PresetDeep: return Loc.L("집중 분석", "Deep analysis");
                case PresetLeak: return Loc.L("누수 추적", "Leak hunt");
                case PresetOff: return Loc.L("꺼짐", "Off");
                default: return Loc.L("직접 설정", "Custom");
            }
        }

        private string RunWebAction(string name)
        {
            string message;
            switch (name)
            {
                case "gc":
                    message = _gc.Running ? Loc.L("이미 메모리를 정리하는 중입니다.", "Cleanup is already running.")
                        : _gc.Start("manual", true, false) ? Loc.L("메모리 정리를 시작했습니다. 결과는 '원인 찾기'의 '자세한 상태'에 나옵니다.", "Cleanup started. The result shows under Full status on Find causes.")
                        : Loc.L("메모리 정리를 시작하지 못했습니다.", "Cleanup could not start.");
                    break;
                case "assets":
                    if (_assetPhase != AssetPhase.Idle)
                    {
                        message = Loc.L("이미 그림·모델을 정리하는 중입니다.", "Textures and models are already being cleaned.");
                        break;
                    }

                    StartAssetUnload("manual", _unloadGcFirst.Value);
                    message = Loc.L("그림·모델 정리를 시작했습니다. 게임이 1~3초 멈출 수 있습니다.", "Texture and model cleanup started. The game may pause for 1-3 s.");
                    break;
                case "leak":
                    RunLeakSnapshot("manual");
                    message = Loc.L("누수 기록을 전용 로그에 남겼습니다.", "Leak snapshot saved to the dedicated log.");
                    break;
                case "diag":
                    _diagMode.Value = !_diagMode.Value;
                    message = _diagMode.Value ? Loc.L("원인 추적 모드를 켰습니다.", "Diagnostic mode on.") : Loc.L("원인 추적 모드를 껐습니다. 요약은 전용 로그에 저장됩니다.", "Diagnostic mode off. The summary went to the dedicated log.");
                    break;
                default:
                    return "{\"error\":\"unknown action\"}";
            }

            return "{\"msg\":" + WebServer.Str(message) + "}";
        }

        // ---------------------------------------------------------------- settings (main thread)

        /// <summary>One settings row for the web page — this plugin's own entries or another plugin's (CompoundingPerf).</summary>
        private sealed class WebSetting
        {
            public string Key;
            public string Category;
            public string SortKey;
            public string Name;
            public string Description;
            public int Order;
            public ConfigEntryBase Entry;
        }

        private IEnumerable<WebSetting> OwnWebSettings() =>
            _localized.Where(e => e.Entry != null && e.Attributes.CustomDrawer == null)
                .Select(e => new WebSetting
                {
                    Key = e.Key,
                    Category = e.Attributes.Category,
                    SortKey = e.CategoryKo,
                    Name = CleanUiText(e.Attributes.DispName),
                    Description = e.Attributes.Description ?? string.Empty,
                    Order = e.Attributes.Order ?? 0,
                    Entry = e.Entry,
                });

        private IEnumerable<WebSetting> AllWebSettings() => OwnWebSettings().Concat(CompoundingPerfSettings());

        private string BuildSettingsJson()
        {
            string json = SettingsJson(AllWebSettings());
            return json.Substring(0, json.Length - 1) + ",\"state\":" + BuildUiState() + "}";
        }

        private string WriteExternal(string mod, string section, string key, string value)
        {
            try
            {
                string stored = ExternalModBridge.Write(mod, section, key, value ?? string.Empty);
                Logger.LogInfo($"[external] {mod}: {section} / {key} = {stored} (from the page)");
                return "{\"ok\":true,\"v\":" + WebServer.Str(stored) + "}";
            }
            catch (FormatException ex)
            {
                return "{\"ok\":false,\"error\":" + WebServer.Str(ex.Message) + "}";
            }
        }

        private string ApplyWebSetting(string key, string value)
        {
            return ApplySetting(AllWebSettings(), key, value);
        }

        private static string CleanUiText(string text) => (text ?? "").Replace("CompoundingPerf", "Tushonka Cleaner").Replace("컴파운드퍼프", "서버 최적화");

        /// <summary>Grouped by category (numbered, so ordinal order is the F12 order), higher Order first like F12.</summary>
        private static string SettingsJson(IEnumerable<WebSetting> settings)
        {
            var json = new StringBuilder(64 * 1024);
            json.Append("{\"groups\":[");
            bool firstGroup = true;
            foreach (IGrouping<string, WebSetting> group in settings
                         .Select((e, i) => new { e, i })
                         .OrderBy(x => x.e.SortKey, StringComparer.Ordinal)
                         .ThenByDescending(x => x.e.Order)
                         .ThenBy(x => x.i)
                         .Select(x => x.e)
                         .GroupBy(e => e.SortKey))
            {
                json.Append(firstGroup ? string.Empty : ",").Append("{\"cat\":").Append(WebServer.Str(CleanUiText(group.First().Category))).Append(",\"items\":[");
                firstGroup = false;
                json.Append(string.Join(",", group.Select(SettingJson)));
                json.Append("]}");
            }

            return json.Append("]}").ToString();
        }

        private static string SettingJson(WebSetting e)
        {
            ConfigEntryBase entry = e.Entry;
            Type type = entry.SettingType;
            AcceptableValueBase acceptable = entry.Description.AcceptableValues;
            string kind = type == typeof(bool) ? "bool" : type == typeof(int) ? "int" : type == typeof(float) ? "float" : "text";
            string extra = string.Empty;
            switch (acceptable)
            {
                case AcceptableValueRange<int> ints:
                    extra = ",\"min\":" + ints.MinValue + ",\"max\":" + ints.MaxValue;
                    break;
                case AcceptableValueRange<float> floats:
                    extra = ",\"min\":" + WebServer.Num(floats.MinValue) + ",\"max\":" + WebServer.Num(floats.MaxValue);
                    break;
                case AcceptableValueList<string> list:
                    kind = "list";
                    extra = ",\"opts\":[" + string.Join(",", list.AcceptableValues.Select(WebServer.Str)) + "]";
                    break;
            }
            if (type.IsEnum)
            {
                kind = "list";
                extra = ",\"opts\":[" + string.Join(",", Enum.GetNames(type).Select(WebServer.Str)) + "]";
            }

            return "{\"key\":" + WebServer.Str(e.Key) + ",\"name\":" + WebServer.Str(CleanUiText(e.Name)) + ",\"desc\":" + WebServer.Str(CleanUiText(e.Description)) +
                   ",\"type\":\"" + kind + "\",\"v\":" + WebServer.Str(entry.GetSerializedValue()) +
                   ",\"def\":" + WebServer.Str(TomlTypeConverter.ConvertToString(entry.DefaultValue, type)) + extra + "}";
        }

        private string ApplySetting(IEnumerable<WebSetting> settings, string key, string value)
        {
            WebSetting target = settings.FirstOrDefault(e => e.Key == key);
            if (target == null || value == null)
            {
                return "{\"ok\":false,\"error\":" + WebServer.Str(Loc.L("모르는 설정입니다.", "Unknown setting.")) + "}";
            }

            string before = target.Entry.GetSerializedValue();
            try
            {
                // Parses, clamps to the allowed range, raises SettingChanged (same as F12) and saves the .cfg.
                target.Entry.BoxedValue = TomlTypeConverter.ConvertToValue(value, target.Entry.SettingType);
            }
            catch (Exception ex)
            {
                return "{\"ok\":false,\"error\":" + WebServer.Str(Loc.L("값을 읽을 수 없습니다: ", "Can't read that value: ") + ex.Message) + ",\"v\":" + WebServer.Str(before) + "}";
            }

            string after = target.Entry.GetSerializedValue();
            if (before != after)
            {
                Logger.LogInfo($"[web] setting {key}: {before} -> {after}");
            }

            return "{\"ok\":true,\"v\":" + WebServer.Str(after) + "}";
        }
    }
}
