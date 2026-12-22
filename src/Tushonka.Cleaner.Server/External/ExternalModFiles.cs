using System.Text;
using System.Text.Json;
using Tushonka.Cleaner.External;

namespace Tushonka.Cleaner.Server.External;

/// <summary>게임이 꺼져 있을 때 외부 모드의 설치 여부와 설정 파일을 다룬다. 바꾼 값은 다음에 게임을 켤 때 적용된다.</summary>
public sealed class ExternalModFiles(string bepInExFolder, IReadOnlyList<ExternalMod>? mods = null)
{
    private static readonly object WriteGate = new();
    private static readonly UTF8Encoding Utf8 = new(false, true); // 깨진 글자가 있으면 고쳐 쓰지 않고 멈춘다
    private readonly IReadOnlyList<ExternalMod> _mods = mods ?? ExternalMod.All;

    public IReadOnlyList<ExternalReport> Read()
    {
        var installed = PluginScan.Installed(Path.Combine(bepInExFolder, "plugins"));
        return _mods.Select(m => Read(m, installed)).ToList();
    }

    private ExternalReport Read(ExternalMod mod, Dictionary<string, string> installed)
    {
        var guid = mod.Guids.FirstOrDefault(installed.ContainsKey);
        if (guid is null) return new ExternalReport(mod, ExternalState.NotInstalled, "", []);

        var version = installed[guid];
        var path = ConfigPath(mod);
        var settings = File.Exists(path) ? BepInExCfg.Parse(File.ReadAllText(path)) : [];
        if (Snapshot(mod) is { } snapshot)
        {
            var known = snapshot.Settings.ToDictionary(s => (s.Section, s.Key));
            settings = settings
                .Where(s => snapshot.Version != version || known.ContainsKey((s.Section, s.Key)))
                .Select(s => known.TryGetValue((s.Section, s.Key), out var k) ? k with { Value = s.Value } : s)
                .ToList();
        }

        return new ExternalReport(mod, ExternalState.Offline, version, settings);
    }

    /// <summary>저장한 값을 돌려준다. 거절이면 FormatException.</summary>
    public string Write(string modId, string section, string key, string value)
    {
        lock (WriteGate)
        {
            var report = Read().FirstOrDefault(r => r.Mod.Id == modId) ?? throw new FormatException("unknown mod");
            if (report.State != ExternalState.Offline) throw new FormatException(report.Mod.Name + " is not installed");
            var setting = report.Settings.FirstOrDefault(s => s.Section == section && s.Key == key) ?? throw new FormatException("unknown setting");
            if (setting.ReadOnly || setting.F12Only) throw new FormatException("this setting can only be changed in the game (F12)");

            var stored = setting.Normalize(value);
            var path = ConfigPath(report.Mod);
            var bytes = File.ReadAllBytes(path);
            var changed = BepInExCfg.Replace(Utf8.GetString(bytes), section, key, stored);
            if (!File.Exists(path + ".tushonka-bak")) File.WriteAllBytes(path + ".tushonka-bak", bytes);
            // 쓰다가 멈춰도 원래 파일이 반쪽이 되지 않게 옆에 다 쓴 뒤 바꾼다.
            File.WriteAllText(path + ".tushonka-new", changed, Utf8);
            File.Move(path + ".tushonka-new", path, true);
            return stored;
        }
    }

    private string ConfigPath(ExternalMod mod) => Path.Combine(bepInExFolder, "config", mod.ConfigFile);

    private ExternalSnapshot? Snapshot(ExternalMod mod)
    {
        var path = Path.Combine(bepInExFolder, "RamCleaner", "external", mod.Id + ".json");
        try
        {
            return File.Exists(path) ? ExternalSnapshot.FromJson(File.ReadAllText(path)) : null;
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            return null; // 없어도 설정 파일만으로 보여 줄 수 있다
        }
    }
}
