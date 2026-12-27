using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 가마솥의 움직임 (기획서 7.4). 재료가 포물선을 그리며 들어가고, 조리하는 동안 김이 나며 뚜껑이 흔들리고,
/// 완성되면 뚜껑이 열려 요리를 바칠 때까지 열려 있다. 모양만 다루며 요리 규칙은 Cauldron에 있다.
/// </summary>
[RequireComponent(typeof(Cauldron))]
public class CauldronEffects : MonoBehaviour
{
    [SerializeField] private Transform lid;
    [Tooltip("조리하는 동안 나는 김. 게임이 시작되면 뚜껑 자리에 만든다.")]
    [SerializeField] private ParticleSystem steamPrefab;

    [Header("재료 넣기")]
    [SerializeField, Min(0.05f)] private float throwTime = 0.45f;
    [Tooltip("포물선이 솟는 높이(m)")]
    [SerializeField, Min(0f)] private float throwHeight = 0.8f;

    [Header("뚜껑")]
    [Tooltip("다 열렸을 때 닫힌 자리에서 옮겨지는 거리(m, 가마솥 기준)")]
    [SerializeField] private Vector3 lidOpenOffset = new Vector3(-0.6f, 0.2f, 0f);
    [Tooltip("다 열렸을 때 기울어지는 각도")]
    [SerializeField] private float lidOpenAngle = 50f;
    [SerializeField, Min(0.05f)] private float lidMoveTime = 0.25f;
    [Tooltip("끓을 때 뚜껑이 흔들리는 각도")]
    [SerializeField, Min(0f)] private float boilShakeAngle = 2.5f;

    [Tooltip("완성될 때 한꺼번에 나는 김의 수")]
    [SerializeField, Min(0)] private int doneSteamCount = 25;

    private Cauldron cauldron;
    private ParticleSystem steam;
    private Vector3 lidPosition;
    private Quaternion lidRotation;
    private float lidOpen; // 0 닫힘, 1 열림
    private int flyingCount;
    private bool wasCooking;

    private void Awake()
    {
        cauldron = GetComponent<Cauldron>();
        lidPosition = lid.localPosition;
        lidRotation = lid.localRotation;

        if (steamPrefab != null)
            steam = Instantiate(steamPrefab, lid.position, steamPrefab.transform.rotation, transform);
    }

    private void Update()
    {
        if (cauldron.IsCooking != wasCooking)
        {
            wasCooking = cauldron.IsCooking;
            UpdateSteam();
        }

        bool shouldOpen = !cauldron.IsCooking && (flyingCount > 0 || cauldron.Dish != ItemType.None);
        lidOpen = Mathf.MoveTowards(lidOpen, shouldOpen ? 1f : 0f, Time.deltaTime / lidMoveTime);

        float shake = cauldron.IsCooking ? Mathf.Sin(Time.time * 35f) * boilShakeAngle : 0f;
        float eased = Mathf.SmoothStep(0f, 1f, lidOpen);

        lid.localPosition = lidPosition + lidOpenOffset * eased;
        lid.localRotation = Quaternion.Euler(shake, 0f, lidOpenAngle * eased) * lidRotation;
    }

    private void UpdateSteam()
    {
        if (steam == null)
            return;

        if (wasCooking)
        {
            steam.Play();
            return;
        }

        steam.Emit(doneSteamCount);
        steam.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    /// <summary>source와 같은 모양을 만들어 가마솥으로 던진다. 들어가면 onLanded를 부른다.</summary>
    public void ThrowIn(GameObject source, Action onLanded)
    {
        GameObject flying = Instantiate(source, source.transform.position, source.transform.rotation);
        flying.transform.localScale = source.transform.lossyScale;
        flying.SetActive(true);

        // 날아가는 동안 조준이나 플레이어를 가로막지 않게 한다.
        foreach (Collider flyingCollider in flying.GetComponentsInChildren<Collider>())
            flyingCollider.enabled = false;

        StartCoroutine(ThrowRoutine(flying.transform, onLanded));
    }

    private IEnumerator ThrowRoutine(Transform flying, Action onLanded)
    {
        flyingCount++;

        Vector3 from = flying.position;
        Vector3 to = transform.TransformPoint(lidPosition);

        for (float elapsed = 0f; elapsed < throwTime; elapsed += Time.deltaTime)
        {
            float t = elapsed / throwTime;
            flying.position = Vector3.Lerp(from, to, t) + Vector3.up * (4f * throwHeight * t * (1f - t));
            yield return null;
        }

        Destroy(flying.gameObject);
        flyingCount--;
        onLanded?.Invoke();
    }
}
