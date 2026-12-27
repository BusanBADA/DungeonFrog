using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 대화, 요리, 일시정지처럼 마우스 커서를 쓰는 창이 열려 있는지 관리한다.
/// 창이 하나라도 열려 있으면 커서를 풀고 플레이어 조작을 막는다.
/// </summary>
public static class UIFocus
{
    private static readonly List<object> openWindows = new List<object>(); // 나중에 연 창이 뒤
    private static int lastClosedFrame = -1;

    public static bool IsOpen => openWindows.Count > 0;

    /// <summary>창을 닫은 키나 클릭이 같은 프레임에 공격, 대화 등으로 이어지지 않게 닫은 프레임도 막는다.</summary>
    public static bool BlocksInput => IsOpen || lastClosedFrame == Time.frameCount;

    /// <summary>
    /// 창을 열지 않고 커서만 잠깐 꺼낸 상태(왼쪽 Alt). 걷기는 되고 시점 회전과 공격은 멈춘다.
    /// </summary>
    public static bool IsCursorHeld { get; private set; }

    /// <summary>
    /// 가장 위에 있는 창인지. Esc로 닫는 창은 이것을 확인해야 겹쳐 열렸을 때 한 번에 하나만 닫힌다.
    /// </summary>
    public static bool IsTop(object window)
    {
        return IsOpen && openWindows[openWindows.Count - 1] == window && lastClosedFrame != Time.frameCount;
    }

    public static void Open(object window)
    {
        if (!openWindows.Contains(window))
            openWindows.Add(window);

        SetCursorLocked(false);
    }

    public static void Close(object window)
    {
        if (!openWindows.Remove(window))
            return;

        lastClosedFrame = Time.frameCount;

        if (!IsOpen)
            SetCursorLocked(!IsCursorHeld);
    }

    public static void SetCursorHeld(bool held)
    {
        if (IsCursorHeld == held)
            return;

        IsCursorHeld = held;

        if (!IsOpen)
            SetCursorLocked(!held);
    }

    public static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    /// <summary>씬을 옮기기 전에 부른다. 커서는 풀린 상태가 된다.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset()
    {
        openWindows.Clear();
        lastClosedFrame = -1;
        IsCursorHeld = false;
        SetCursorLocked(false);
    }
}
