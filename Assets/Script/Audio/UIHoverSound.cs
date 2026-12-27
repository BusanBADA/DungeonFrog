using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// 누를 수 있는 버튼(슬라이더, 체크 상자 포함)에 마우스를 올리면 소리를 낸다.
/// 게임이 시작될 때 자동으로 만들어져 모든 씬을 살피므로, 새 버튼에도 따로 붙일 것이 없다.
/// </summary>
[AddComponentMenu("")]
public class UIHoverSound : MonoBehaviour
{
    private Selectable hovered;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        GameObject holder = new GameObject(nameof(UIHoverSound));
        DontDestroyOnLoad(holder);
        holder.AddComponent<UIHoverSound>();
    }

    private void LateUpdate()
    {
        // 슬라이더를 끄는 동안 다른 버튼 위를 지나가도 소리를 내지 않는다.
        if (Mouse.current == null || Mouse.current.leftButton.isPressed)
            return;

        Selectable current = FindUnderMouse();

        if (current == hovered)
            return;

        hovered = current;

        // 가만히 있는 마우스 밑에 창이 열린 것은 올린 것으로 보지 않는다.
        if (hovered != null && Mouse.current.delta.ReadValue() != Vector2.zero)
            UISoundPlayer.Play(UISoundType.Hover);
    }

    /// <summary>마우스 아래에 있고 지금 누를 수 있는 것. 없으면 null.</summary>
    private static Selectable FindUnderMouse()
    {
        if (Cursor.lockState == CursorLockMode.Locked || EventSystem.current == null ||
            !(EventSystem.current.currentInputModule is InputSystemUIInputModule module))
            return null;

        GameObject target = module.GetLastRaycastResult(Mouse.current.deviceId).gameObject;

        if (target == null)
            return null;

        Selectable selectable = target.GetComponentInParent<Selectable>();
        return selectable != null && selectable.IsInteractable() ? selectable : null;
    }
}
