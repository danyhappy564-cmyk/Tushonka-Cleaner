// SPDX-License-Identifier: GPL-3.0-only
#nullable enable
using BepInEx.Configuration;

namespace Tushonka.Cleaner.Client.EngineFixes.Config;

/// <summary>
/// 1.3.1 투숀카 쪽에서 더한 E 설정(원작 Settings.cs는 원작 갱신 병합을 위해 건드리지 않음).
/// 텍스처 스트리밍 담당은 L2(darkarchon)·E3 게이트가 정해지기 전에 알아야 하므로 다른 E 설정보다 먼저 묶습니다.
/// </summary>
internal static partial class Settings
{
    public static ConfigEntry<bool> UseEngineFixesTextureStreaming = null!;

    /// <summary>CleanerPlugin이 DarkarchonGate.Decide 전에 부릅니다. 값은 시작 때 한 번만 읽습니다(재시작 필요).</summary>
    internal static void BindTushonka(ConfigFile config)
    {
        if (UseEngineFixesTextureStreaming != null) return;
        UseEngineFixesTextureStreaming = config.Bind(SectionRendering, "Use EngineFixes texture streaming", true,
            new ConfigDescription(
                "Tushonka 1.3.1: ON (default) = EngineFixes' Texture MipStreaming fixes handle texture streaming and Tushonka's L2 MipStreaming stays off. "
                + "OFF = the 1.3.0 behavior (L2 handles it, EngineFixes MipStreaming stays off). Only one of the two can run because they patch the same game code. "
                + "Needs MIP Streaming ON in game Graphics settings to do anything. Restart the game after changing.",
                null,
                new ConfigurationManagerAttributes { Order = 65, IsAdvanced = false }));
        EngineFixesCompat.MipChoice = UseEngineFixesTextureStreaming.Value ? TextureStreamingOwner.EngineFixes : TextureStreamingOwner.TushonkaL2;
    }
}
