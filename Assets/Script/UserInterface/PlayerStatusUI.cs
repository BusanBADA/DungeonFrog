using UnityEngine;

/// <summary>화면 왼쪽 위의 HP 막대와 스태미나 막대. 위치와 크기는 InGameMenuUI 프리팹에서 바꾼다.</summary>
public class PlayerStatusUI : MonoBehaviour
{
    [SerializeField] private StatusBar healthBar;
    [SerializeField] private StatusBar staminaBar;

    private PlayerHealth health;
    private PlayerStamina stamina;

    private void Update()
    {
        // 플레이어는 씬이 열린 뒤에 만들어지므로 찾을 때까지 계속 찾는다.
        if (health == null)
            health = FindFirstObjectByType<PlayerHealth>();

        if (stamina == null)
            stamina = FindFirstObjectByType<PlayerStamina>();

        if (health != null)
            healthBar.Show(health.Current, health.Max);

        if (stamina != null)
            staminaBar.Show(stamina.Current, stamina.Max);
    }
}
