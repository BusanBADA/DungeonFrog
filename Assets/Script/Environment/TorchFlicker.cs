using UnityEngine;

/// <summary>횃불과 랜턴의 불빛을 은은하게 흔든다.</summary>
[RequireComponent(typeof(Light))]
public class TorchFlicker : MonoBehaviour
{
    [Tooltip("밝기가 흔들리는 폭. 0.15면 원래 밝기의 85~115%")]
    [SerializeField, Range(0f, 0.5f)] private float amount = 0.15f;

    [Tooltip("흔들리는 빠르기")]
    [SerializeField, Min(0f)] private float speed = 4f;

    private Light torchLight;
    private float baseIntensity;
    private float offset;

    private void Awake()
    {
        torchLight = GetComponent<Light>();
        baseIntensity = torchLight.intensity;

        // 횃불마다 다르게 흔들리게 한다.
        offset = Random.value * 100f;
    }

    private void Update()
    {
        float noise = Mathf.PerlinNoise(offset, Time.time * speed) * 2f - 1f;
        torchLight.intensity = baseIntensity * (1f + noise * amount);
    }
}
