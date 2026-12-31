using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using Tushonka.Cleaner.External;

namespace Tushonka.Cleaner.Client.External
{
    /// <summary>
    /// 게임이 켜져 있을 때 외부 모드(EngineFixes 등)의 설정을 읽고 바꾼다. 그 모드가 BepInEx에 등록한 설정만 쓰므로
    /// 그 모드의 코드를 부르거나 고치지 않는다. 주 스레드에서만 쓴다.
    /// </summary>
    internal static class ExternalModBridge
    {
        /// <summary>외부 모드 설정이 바뀐 시점(페이지·F12·원작 자신 모두). 시각은 유닉스 초.</summary>
        internal static readonly ChangeMarks Marks = new();

        private static string SnapshotFolder => Path.Combine(BepInEx.Paths.BepInExRootPath, "RamCleaner", "external");

        internal static List<ExternalReport> ReadAll()
        {
            Dictionary<string, string> files = null;
            return ExternalMod.All.Select(mod =>
            {
                if (Find(mod) is { } plugin)
                {
                    return new ExternalReport(mod, ExternalState.Live, plugin.Info.Metadata.Version.ToString(), Read(plugin.Config));
                }

                files ??= PluginScan.Installed(BepInEx.Paths.PluginPath);
                string guid = mod.Guids.FirstOrDefault(files.ContainsKey);
                return new ExternalReport(mod, guid == null ? ExternalState.NotInstalled : ExternalState.InstalledNotLoaded, guid == null ? "" : files[guid], Array.Empty<ExternalSetting>());
            }).ToList();
        }

        /// <summary>바꾸고 저장한 값. 거절이면 FormatException. 원작의 '설정 바뀜' 알림이 그대로 불려 바로 적용된다.</summary>
        internal static string Write(string modId, string section, string key, string value)
        {
            ExternalMod mod = ExternalMod.All.FirstOrDefault(m => m.Id == modId) ?? throw new FormatException("unknown mod");
            ConfigFile config = (Find(mod) ?? throw new FormatException(mod.Name + " is not loaded")).Config;
            ConfigEntryBase entry = config.Select(p => p.Value).FirstOrDefault(e => e.Definition.Section == section && e.Definition.Key == key);
            ExternalSetting setting = (entry == null ? null : Describe(entry)) ?? throw new FormatException("unknown setting");
            if (setting.ReadOnly || setting.F12Only)
            {
                throw new FormatException("this setting can only be changed in the game (F12)");
            }

            object parsed;
            string stored = setting.Normalize(value);
            try
            {
                parsed = TomlTypeConverter.ConvertToValue(stored, entry.SettingType);
            }
            catch (Exception ex)
            {
                throw new FormatException(ex.Message, ex);
            }

            entry.BoxedValue = parsed;
            if (!config.SaveOnConfigSet)
            {
                config.Save();
            }

            return entry.GetSerializedValue();
        }

        /// <summary>게임이 꺼졌을 때 서버가 볼 목록을 저장하고(설정 파일을 다시 읽을 때마다 새로), 바뀐 시점을 기록한다. 시작할 때 한 번 부른다.</summary>
        internal static void Watch(Action<string> warn)
        {
            foreach (ExternalMod mod in ExternalMod.All)
            {
                if (Find(mod) is { } plugin)
                {
                    SaveSnapshot(mod, plugin, warn);
                    plugin.Config.ConfigReloaded += (_, _) => SaveSnapshot(mod, plugin, warn);
                    Dictionary<ConfigDefinition, string> values = plugin.Config.ToDictionary(p => p.Key, p => p.Value.GetSerializedValue());
                    plugin.Config.SettingChanged += (_, change) =>
                    {
                        ConfigEntryBase entry = change.ChangedSetting;
                        string to = entry.GetSerializedValue(), from;
                        lock (values)
                        {
                            from = values.GetValueOrDefault(entry.Definition, "");
                            values[entry.Definition] = to;
                        }

                        Marks.Add(mod.Id, entry.Definition.Section + "|" + entry.Definition.Key, from, to, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000d);
                    };
                }
            }
        }

        private static void SaveSnapshot(ExternalMod mod, Plugin plugin, Action<string> warn)
        {
            try
            {
                Directory.CreateDirectory(SnapshotFolder);
                File.WriteAllText(Path.Combine(SnapshotFolder, mod.Id + ".json"),
                    new ExternalSnapshot { Version = plugin.Info.Metadata.Version.ToString(), Settings = Read(plugin.Config).ToArray() }.ToJson());
            }
            catch (Exception ex)
            {
                warn($"[external] {mod.Name}: could not save its settings list for the server page: {ex.Message}");
            }
        }

        /// <summary>그 모드가 지금 실려 있으면 이름, 아니면 null. 같은 일을 하는 우리 기능이 비켜날 때 쓴다.</summary>
        internal static string LoadedName(string modId) => ExternalMod.All.FirstOrDefault(m => m.Id == modId) is { } mod
            ? Find(mod) != null ? mod.Name : null
            : IL2CPPChainloader.Instance.Plugins.TryGetValue(modId, out PluginInfo other) ? other.Metadata.Name : null; // 탭이 없는 모드는 모드 ID로 찾는다

        private sealed record Plugin(PluginInfo Info, ConfigFile Config);

        private static Plugin Find(ExternalMod mod)
        {
            foreach (string guid in mod.Guids)
            {
                if (IL2CPPChainloader.Instance.Plugins.TryGetValue(guid, out PluginInfo info) && info.Instance is BasePlugin plugin)
                {
                    return new Plugin(info, plugin.Config);
                }
            }

            return null;
        }

        private static List<ExternalSetting> Read(ConfigFile config) => config.Select(p => Describe(p.Value)).Where(s => s != null).ToList();

        /// <summary>설정 하나의 모양. 원작이 숨긴 항목이면 null.</summary>
        private static ExternalSetting Describe(ConfigEntryBase entry)
        {
            Type type = entry.SettingType;
            string Text(object value) => TomlTypeConverter.ConvertToString(value, type);
            object[] tags = entry.Description?.Tags ?? Array.Empty<object>();
            if (Tag(tags, "Browsable") is false)
            {
                return null;
            }

            AcceptableValueBase limits = entry.Description?.AcceptableValues;
            var options = Array.Empty<string>();
            if (Member(limits, "AcceptableValues") is Array allowed)
            {
                options = allowed.Cast<object>().Select(Text).ToArray();
            }
            else if (type.IsEnum && !type.IsDefined(typeof(FlagsAttribute), false))
            {
                options = Enum.GetNames(type);
            }

            bool number = type.IsPrimitive && type != typeof(bool) && type != typeof(char);
            return new ExternalSetting
            {
                Section = entry.Definition.Section,
                Key = entry.Definition.Key,
                Name = Tag(tags, "DispName") as string ?? Tag(tags, "DisplayName") as string ?? entry.Definition.Key,
                Description = Tag(tags, "Description") as string ?? entry.Description?.Description ?? "",
                Kind = options.Length > 0 ? "list" : type == typeof(bool) ? "bool"
                    : type == typeof(float) || type == typeof(double) || type == typeof(decimal) ? "float"
                    : type == typeof(int) || type == typeof(short) || type == typeof(byte) ? "int" : "text",
                Value = entry.GetSerializedValue(),
                Default = Text(entry.DefaultValue),
                Min = number ? Number(Member(limits, "MinValue")) : null,
                Max = number ? Number(Member(limits, "MaxValue")) : null,
                Options = options,
                Advanced = Tag(tags, "IsAdvanced") is true || tags.Contains("Advanced"),
                ReadOnly = Tag(tags, "ReadOnly") is true || Tag(tags, "IsReadOnly") is true,
                F12Only = Tag(tags, "CustomDrawer") != null || Tag(tags, "CustomHotkeyDrawer") != null,
            };
        }

        private static double? Number(object value) => value == null ? null : Convert.ToDouble(value, System.Globalization.CultureInfo.InvariantCulture);

        // 꼬리표(ConfigurationManagerAttributes)는 모드마다 자기 형식을 가지므로 이름으로 읽는다. .NET 표준 표시(Browsable 등)도 속성 이름이 같다.
        private static object Tag(object[] tags, string name) => tags.Select(t => Member(t, name)).FirstOrDefault(v => v != null);

        private static object Member(object owner, string name)
        {
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public;
            if (owner == null || owner is string)
            {
                return null;
            }

            Type type = owner.GetType();
            // 표준 표시는 기본값도 답하므로(예: BrowsableAttribute.IsReadOnly 없음) 있는 이름만 읽는다.
            return type.GetProperty(name, Flags)?.GetValue(owner) ?? type.GetField(name, Flags)?.GetValue(owner);
        }
    }
}
