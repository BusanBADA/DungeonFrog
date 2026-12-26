using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 버튼에 붙이면 누를 때 소리가 난다. 새 버튼에는 Add Component > UI > 버튼 소리 로 추가한다.
/// </summary>
[RequireComponent(typeof(Button))]
[AddComponentMenu("UI/버튼 소리")]
public class UIButtonSound : MonoBehaviour
{
    [SerializeField] private UISoundType sound = UISoundType.Click;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(() => UISoundPlayer.Play(sound));
    }
}
