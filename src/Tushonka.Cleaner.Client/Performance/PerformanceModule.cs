#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using BepInEx.Logging;

namespace Tushonka.Cleaner.Client.Performance;

/// <summary>서버 모드의 설정을 게임에서 보고 바꾸는 부분(관리 페이지와 F12가 함께 씀).</summary>
internal sealed class PerformanceModule
{
    internal static PerformanceModule? Instance { get; private set; }
    private ServerSettingsMenu? _menu;
    internal IReadOnlyList<ConfigEntryBase> Settings { get; private set; } = Array.Empty<ConfigEntryBase>();
    internal bool Ready => _menu != null;
    internal bool Connected => _menu?.Connected ?? false;
    internal string Status => _menu?.StatusText ?? "";
    /// <summary>1.3.1: 웹은 자기 언어를 고르므로 상태 줄을 언어별로 따로 줍니다.</summary>
    internal string StatusIn(bool en) => _menu?.StatusTextIn(en) ?? "";
    internal string LastResult => _menu?.LastResult ?? "";
    internal void Refresh() => _menu?.RequestRefresh();
    internal void SetLanguage(string language) => _menu?.SetLanguage(language);

    internal void Initialize(ConfigFile config, ManualLogSource logger)
    {
        Instance = this;
        try
        {
            var previous = new HashSet<ConfigDefinition>(config.Keys);
            _menu = new ServerSettingsMenu(config, logger);
            Settings = config.Keys.Where(k => !previous.Contains(k)).Select(k => config[k]).ToArray();
        }
        catch (Exception ex)
        {
            logger.LogError($"server settings failed to initialize: {ex}");
        }
    }

    internal void Tick() => _menu?.Update();
}
