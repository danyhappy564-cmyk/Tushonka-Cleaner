#nullable enable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using Tushonka.Cleaner.External;

namespace Tushonka.Cleaner;

/// <summary>
/// 관리 페이지의 틀(위 막대, 왼쪽 메뉴, 스크립트 순서). 게임이 켜졌을 때의 게임 쪽 웹 서버와 꺼졌을 때의 SPT 서버가
/// 같은 것을 쓰므로 두 화면이 달라질 수 없다. 화면 파일(web.*)은 두 DLL에 똑같이 들어 있다.
/// </summary>
public sealed class SiteShell(bool en, bool gameRunning, string version, string boot)
{
    /// <summary>주소 → (화면 파일, 스크립트들). "report"와 "history"는 자료로 만들어서 여기 없다.</summary>
    private static readonly Dictionary<string, (string Html, string[] Scripts)> Pages = new()
    {
        [""] = ("live.html", ["dashboard.js"]),
        ["causes"] = ("causes.html", ["dashboard.js"]),
        ["settings"] = ("settings.html", ["advanced.js", "settings.js"]),
        ["diagnostics"] = ("diagnostics.html", ["settings.js"]),
        ["external"] = ("external.html", ["external.js"]),
    };

    private string L(string ko, string english) => en ? english : ko;

    public static string Asset(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("web." + name) ?? throw new FileNotFoundException(name + " is not embedded");
        return new StreamReader(stream, Encoding.UTF8).ReadToEnd();
    }

    /// <summary>고정 화면. 모르는 주소면 null.</summary>
    public string? Page(string path)
    {
        path = path is "live" or "index.html" ? "" : path;
        return Pages.TryGetValue(path, out var page) ? Wrap(path, Asset(page.Html), page.Scripts) : null;
    }

    public string Wrap(string active, string content, params string[] scripts)
    {
        var sb = new StringBuilder(96 * 1024);
        sb.Append("<!doctype html><html lang=\"").Append(L("ko", "en")).Append("\"><head><meta charset=\"utf-8\">")
          .Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>Tushonka Cleaner</title><style>")
          .Append(ReportAssets.Css).Append("</style></head><body data-page=\"").Append(active.Length == 0 ? "live" : active).Append("\">")
          .Append(Frame(active)).Append("<main class=\"viz-root\">").Append(content).Append("<div id=\"tip\" role=\"tooltip\"></div></main><script>")
          .Append(ReportAssets.Js).Append("</script>");
        foreach (string file in scripts) sb.Append("<script>").Append(Asset(file)).Append("</script>");
        return sb.Append(gameRunning ? "" : WatchGame).Append("</body></html>").ToString();
    }

    /// <summary>저장된 보고서나 이번 세션 보고서(그 자체로 완성된 페이지)에 메뉴를 씌운다.</summary>
    public string WrapReport(string html, string active, bool nested, string toolbar = "", string scripts = "")
    {
        const string main = "<main class=\"viz-root\">";
        int at = html.IndexOf(main, System.StringComparison.Ordinal);
        if (at < 0) return html;
        html = html.Insert(at + main.Length, RecordTabs(active) + toolbar + scripts).Insert(at, Frame(active));
        // reports/ 아래에서 열리므로 메뉴의 상대 주소를 한 칸 위로 맞춘다.
        return nested ? html.Replace("<head>", "<head><base href=\"../\">") : html;
    }

    public string RecordTabs(string active)
    {
        string Tab(string href, string ko, string english) =>
            "<a href=\"" + href + "\"" + (active == href ? " aria-current=\"page\"" : "") + ">" + L(ko, english) + "</a>";
        return "<div class=\"seg record-tabs\" data-keep>" + Tab("report", gameRunning ? "이번 세션" : "마지막 세션", gameRunning ? "This session" : "Last session") + Tab("history", "지난 기록", "Past sessions") + "</div>";
    }

    public string History(IEnumerable<(string Href, string Started, string Saved, long Kb, bool Current)> rows)
    {
        var list = rows.ToList();
        var sb = new StringBuilder();
        sb.Append(RecordTabs("history")).Append("<header class=\"page-head\"><div><h1>").Append(L("지난 기록", "Past sessions")).Append("</h1><p>")
          .Append(L("게임을 켠 동안의 레이드를 보고서 하나로 묶어 저장합니다. 최근 15개까지 보관합니다.", "Each time you run the game, its raids are saved as one report. The latest 15 are kept."))
          .Append("</p></div></header>");
        if (list.Count == 0) return sb.Append(EmptyReport()).ToString();

        sb.Append("<section class=\"card\"><div class=\"scroll\"><table><thead><tr><th>").Append(L("게임을 켠 때", "Game started")).Append("</th><th>")
          .Append(L("마지막 저장", "Last saved")).Append("</th><th class=\"n\">").Append(L("크기 (KB)", "Size (KB)")).Append("</th></tr></thead><tbody>");
        foreach (var r in list)
        {
            sb.Append("<tr><td><a href=\"").Append(r.Href).Append("\">").Append(WebUtility.HtmlEncode(r.Started)).Append("</a>")
              .Append(r.Current ? " <span class=\"chip good\">" + L("이번 세션", "This session") + "</span>" : "")
              .Append("</td><td>").Append(r.Saved).Append("</td><td class=\"n\">").Append(r.Kb).Append("</td></tr>");
        }

        return sb.Append("</tbody></table></div></section>").ToString();
    }

    /// <summary>RamCleaner-report-20261223-031500.html → 2026-12-23 03:15</summary>
    public static string ReportStart(string file)
    {
        string stamp = Path.GetFileNameWithoutExtension(file).Replace("RamCleaner-report-", "");
        return System.DateTime.TryParseExact(stamp, "yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var t)
            ? t.ToString("yyyy-MM-dd HH:mm") : stamp;
    }

    public string EmptyReport() => "<section class=\"card empty\"><h2>" + L("아직 저장된 보고서가 없습니다", "No saved reports yet") + "</h2><p>" +
        L("'간단 확인'이나 '집중 분석' 모드에서 레이드 한 판이 끝나면 생깁니다.", "One appears after a raid finishes in Quick check or Deep analysis mode.") +
        "</p><a class=\"btn\" href=\"settings#memory\">" + L("메모리 모드 고르기", "Choose a memory mode") + "</a></section>";

    private const string WatchGame = "<script>setInterval(function(){if(document.hidden)return;fetch('offline/api/online',{cache:'no-store'}).then(function(r){return r.json();}).then(function(s){if(s.online)location.reload();}).catch(function(){});},5000);</script>";

    private static string Icon(string paths) => "<svg class=\"ic\" viewBox=\"0 0 24 24\" aria-hidden=\"true\">" + paths + "</svg>";

    /// <summary>위 막대와 왼쪽 메뉴, 그리고 모든 화면이 쓰는 스크립트. &lt;main&gt; 바로 앞에 넣는다.</summary>
    private string Frame(string active)
    {
        string section = active switch { "diagnostics" => "settings", "history" => "report", _ => active };
        string Item(string href, string id, string icon, string text, string extra = "") =>
            "<a class=\"nav-btn\" href=\"" + href + "\"" + extra + (section == id && extra.Length == 0 ? " aria-current=\"page\"" : "") + ">" + Icon(icon) + "<span>" + text + "</span></a>";
        string Option(string value, string text) => "<option value=\"" + value + "\">" + text + "</option>";

        var sb = new StringBuilder(64 * 1024);
        // 저장한 화면 밝기를 그리기 전에 정한다. 고른 적이 없으면 어둡게.
        sb.Append("<script data-keep>(function(){var t;try{t=localStorage.getItem('tc-theme')}catch(e){}document.documentElement.dataset.theme=t==='light'?'light':t==='auto'&&matchMedia('(prefers-color-scheme:light)').matches?'light':'dark'})();</script>")
          .Append("<style data-keep>").Append(Asset("web.css")).Append("</style>")
          .Append("<header class=\"appbar\"><button type=\"button\" class=\"menu-btn\" data-menu aria-expanded=\"false\" aria-controls=\"drawer\" aria-label=\"").Append(L("메뉴", "Menu")).Append("\">")
          .Append(Icon("<path d=\"M4 7h16M4 12h16M4 17h16\"/>")).Append("</button><a class=\"brand\" href=\"./\">")
          .Append("<svg viewBox=\"0 0 32 32\" aria-hidden=\"true\"><rect x=\"5\" y=\"6\" width=\"22\" height=\"20\" rx=\"4\"/><path d=\"M5 11h22M5 21h22M9 16h4l2-3 3 6 2-3h3\"/></svg>")
          .Append("<span><b>Tushonka Cleaner</b><small>").Append(WebUtility.HtmlEncode(version)).Append(" · SPT 5.0</small></span></a><div class=\"tools\"><label><span>")
          .Append(L("언어", "Language")).Append("</span><select data-language>").Append(Option("auto", L("자동", "Auto"))).Append(Option("ko", "한국어")).Append(Option("en", "English"))
          .Append("</select></label><label><span>").Append(L("화면", "Theme")).Append("</span><select data-theme-select>").Append(Option("dark", L("어둡게", "Dark")))
          .Append(Option("light", L("밝게", "Light"))).Append(Option("auto", L("자동", "Auto"))).Append("</select></label></div></header>")
          .Append("<nav class=\"drawer\" id=\"drawer\" aria-label=\"").Append(L("화면 이동", "Pages")).Append("\"><p class=\"nav-cap\">").Append(L("모니터링", "Monitoring")).Append("</p>")
          .Append(Item("./", "", "<path d=\"M4 18a8 8 0 1 1 16 0M12 18l4-6\"/>", L("현황", "Overview")))
          .Append(Item("causes", "causes", "<circle cx=\"11\" cy=\"11\" r=\"6\"/><path d=\"m20 20-4.5-4.5\"/>", L("원인 찾기", "Find causes")))
          .Append(Item("report", "report", "<path d=\"M6 3h9l4 4v14H6zM10 12h5M10 16h5\"/>", L("기록", "Records")))
          .Append("<p class=\"nav-cap\">").Append(L("조정", "Adjust")).Append("</p>")
          .Append(Item("settings", "settings", "<path d=\"M4 7h9M17 7h3M4 17h3M11 17h9\"/><circle cx=\"15\" cy=\"7\" r=\"2\"/><circle cx=\"9\" cy=\"17\" r=\"2\"/>", L("설정", "Settings")))
          .Append("<p class=\"nav-cap\">").Append(L("다른 모드", "Other mods")).Append("</p>");
        foreach (var mod in ExternalMod.All)
        {
            sb.Append(Item("external#" + mod.Id, "external", "<path d=\"M9 3v5M15 3v5M6 8h12v3a6 6 0 0 1-12 0zM12 17v4\"/>", WebUtility.HtmlEncode(mod.Name), " data-mod=\"" + mod.Id + "\""));
        }

        return sb.Append("<p class=\"drawer-foot\"><i class=\"dot").Append(gameRunning ? " on" : "").Append("\"></i><span id=\"link-state\">")
          .Append(gameRunning ? L("게임에 연결됨", "Connected to the game") : L("게임이 꺼져 있음", "The game is closed")).Append("</span></p></nav><div class=\"scrim\" data-menu></div>")
          .Append("<div class=\"toast\" id=\"toast\" role=\"status\" aria-live=\"polite\"></div>")
          .Append("<script data-keep>window.TC_BOOT=").Append(boot.Replace("<", "\\u003c")).Append(";</script><script data-keep>")
          .Append(Asset("i18n.js")).Append("</script><script data-keep>").Append(Asset("common.js")).Append("</script>").ToString();
    }
}
