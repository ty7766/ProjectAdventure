using UnityEngine;

/// <summary>
/// 부팅 스플래시가 화면을 덮고 있거나 팝업을 보류해야 하는 구간을 알리는 전역 게이트.
/// 타이틀 씬에서 바로 시작할 때는 아무것도 설정하지 않으므로 기본값(false)으로 동작한다.
/// </summary>
public static class BootGate
{
    public static bool IsScreenCovered { get; internal set; }
    public static bool PromptsBlocked { get; internal set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        IsScreenCovered = false;
        PromptsBlocked = false;
    }
}
