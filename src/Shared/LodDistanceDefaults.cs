#nullable disable
namespace Tushonka.Cleaner;

/// <summary>
/// 1.3.0 Task 5b: 그래픽 단계의 먼 물체 거리(Graphics.Tuning LodMaxPercent·LodBalancedPercent) 기본값.
/// 1.2.x는 많이 가림 67%·조금 더 85%였고, 맨눈으로 보면 드럼통 같은 먼 물체가 사라지는 문제가 있어 기본 100%로 바꿨습니다.
/// BepInEx는 cfg에 저장된 값을 우선하므로, 옛 판 cfg에 옛 기본값이 그대로 있으면 한 번만 100으로 옮깁니다(사용자가 바꾼 값은 둠).
/// </summary>
public static class LodDistanceDefaults
{
    public const int Default = 100;
    public const int OldMax = 67;
    public const int OldBalanced = 85;
    /// <summary>이 번호보다 낮은 Config version이면 옮깁니다(CleanerPlugin.Settings CurrentConfigVersion과 같음).</summary>
    public const int ConfigVersion = 300;

    /// <summary>
    /// 이번 실행을 시작할 때 cfg에 있던 Config version. 플러그인 설정 이전(MigrateSettings)이 판 번호를 올리기 전에 넣고,
    /// 그래픽 설정(CleanupSettings)이 묶일 때 한 번 쓰고 ConfigVersion으로 되돌립니다. 기본값은 '옮길 것 없음'(시험·다른 호출).
    /// </summary>
    public static int VersionAtStart = ConfigVersion;

    public static int Migrate(int configVersion, int saved, int oldDefault)
        => configVersion < ConfigVersion && saved == oldDefault ? Default : saved;
}
