using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using Tushonka.Cleaner.Client.Performance;
using UnityEngine;

namespace Tushonka.Cleaner.Client
{
    public partial class CleanerPlugin
    {
        public const string ModGuid = "com.zzap.tushonka.cleaner";
        public const string ModName = "Tushonka Cleaner";
        public const string ModVersion = "2.0.0";

        private readonly PerformanceModule _performance = new PerformanceModule();
        private Dictionary<string, string> _legacyValues;
        private int _migratedCount;

        private void PrepareIntegration()
        {
            var oldConfig = Path.Combine(BepInEx.Paths.ConfigPath, "com.cactuspie.ramcleanerinterval.cfg");
            if (!File.Exists(Config.ConfigFilePath) && File.Exists(oldConfig))
            {
                try { _legacyValues = LegacyConfigMigration.Parse(false, File.ReadAllLines(oldConfig)); }
                catch (Exception ex) { Logger.LogWarning($"구형 RAM 설정을 읽지 못했습니다: {ex.Message}"); }
            }
        }

        private ConfigEntry<T> BindMigrated<T>(string section, string key, T defaultValue, ConfigDescription description)
        {
            var entry = Config.Bind(section, key, defaultValue, description);
            if (_legacyValues != null && LegacyConfigMigration.TryGet(_legacyValues, section, key, out var value))
            {
                try { entry.SetSerializedValue(value); _migratedCount++; }
                catch (Exception ex) { Logger.LogWarning($"설정 이전 건너뜀: {section}/{key}: {ex.Message}"); }
            }
            return entry;
        }

        private void CompleteIntegrationSettings()
        {
            if (_legacyValues != null)
            {
                Config.Save();
                Logger.LogInfo($"구형 RAM 설정 {_migratedCount}개를 같은 절·키로 이전했습니다. 원본 cfg는 보존했습니다.");
                _legacyValues = null;
            }
            _performance.Initialize(Config, Logger);
            InitializeSimpleUi();
        }

    }
}
