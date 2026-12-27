using System;
using UnityEngine;

/// <summary>
/// 뼈 소지팡이가 쏘는 보랏빛 마법 구슬. 조준한 방향으로 날아가 처음 닿는 적 하나를 맞히고, 벽에 막히면 터진다.
/// 판정은 눈에서 조준선을 따라가고, 모양만 손 근처에서 나와 조준선으로 모인다. 모양은 모두 코드로 만든다.
/// </summary>
public class MagicProjectile : MonoBehaviour
{
    private const float JoinDistance = 3f; // 손에서 나온 구슬이 조준선에 모이는 거리(m)
    private const float GlowSize = 0.45f;
    private const float CoreSize = 0.16f;
    private const float LightIntensity = 3f;
    private const float SparksPerMeter = 6f;
    private const int BurstCount = 24;
    private const float FadeTime = 0.6f;

    private static Texture2D glowTexture;
    private static Sprite glowSprite;
    private static Material glowMaterial;

    private Transform visual;
    private Transform glow;
    private Transform core;
    private Transform view;
    private Light shine;
    private ParticleSystem sparks;

    private Color color;
    private Vector3 direction;
    private Vector3 handOffset;
    private float speed;
    private float range;
    private float radius;
    private float travelled;
    private float sparkDebt;
    private float fadeElapsed = -1f;
    private Action<EnemyBase> onHit;

    /// <summary>구슬을 쏜다. 적에게 맞으면 onHit을 한 번 부른다.</summary>
    public static void Launch(Transform view, Vector3 handPosition, RangedWeapon weapon, Color color,
        Action<EnemyBase> onHit)
    {
        MagicProjectile bolt = new GameObject("MagicProjectile").AddComponent<MagicProjectile>();
        bolt.transform.position = view.position;
        bolt.view = view;
        bolt.direction = view.forward;
        bolt.handOffset = handPosition - view.position;
        bolt.speed = weapon.ProjectileSpeed;
        bolt.range = weapon.Range;
        bolt.radius = weapon.ProjectileRadius;
        bolt.color = color;
        bolt.onHit = onHit;
        bolt.CreateVisual();
    }

    private void Update()
    {
        if (fadeElapsed >= 0f)
        {
            fadeElapsed += Time.deltaTime;
            shine.intensity = LightIntensity * 2f * Mathf.Clamp01(1f - fadeElapsed / (FadeTime * 0.5f));
            return;
        }

        float step = Mathf.Min(speed * Time.deltaTime, range - travelled);

        if (step <= 0f)
            return;

        if (FindHit(step, out EnemyBase enemy, out Vector3 point))
        {
            if (enemy != null)
                onHit?.Invoke(enemy);

            Burst(point);
            return;
        }

        transform.position += direction * step;
        travelled += step;
        PlaceVisual();
        EmitTrailSparks(step);

        if (travelled >= range)
            Burst(visual.position);
    }

    /// <summary>이번에 움직일 거리 안에서 닿는 것을 찾는다. 벽이면 enemy는 null이다.</summary>
    private bool FindHit(float step, out EnemyBase enemy, out Vector3 point)
    {
        // 이미 몸 안에 들어와 있는 적은 광선이 지나치므로 먼저 확인한다.
        foreach (Collider overlap in Physics.OverlapSphere(transform.position, 0.05f,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            enemy = overlap.GetComponentInParent<EnemyBase>();
            point = visual.position;

            if (enemy != null)
                return true;
        }

        Ray path = new Ray(transform.position, direction);
        bool isBlocked = Physics.Raycast(path, out RaycastHit hit, step,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        if (isBlocked)
        {
            enemy = hit.collider.GetComponentInParent<EnemyBase>();
            point = hit.point + hit.normal * 0.1f;

            if (enemy != null)
                return true;
        }

        // 살짝 빗나가도 맞게 한다. 벽에는 이 굵기를 쓰지 않아야 좁은 곳에서 벽에 스쳐 터지지 않는다.
        float reach = isBlocked ? hit.distance : step;

        if (Physics.SphereCast(path, radius, out RaycastHit near, reach,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            enemy = near.collider.GetComponentInParent<EnemyBase>();
            point = near.point + near.normal * 0.1f;

            if (enemy != null)
                return true;
        }

        enemy = null;
        point = hit.point + hit.normal * 0.1f;
        return isBlocked;
    }

    private void Burst(Vector3 point)
    {
        fadeElapsed = 0f;
        visual.position = point;
        glow.gameObject.SetActive(false);
        core.gameObject.SetActive(false);

        for (int i = 0; i < BurstCount; i++)
            EmitSpark(point, UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(1f, 3.5f), 0.14f);

        Destroy(gameObject, FadeTime);
    }

    private void PlaceVisual()
    {
        float join = Mathf.SmoothStep(1f, 0f, travelled / JoinDistance);
        visual.position = transform.position + handOffset * join;

        if (view != null)
            visual.rotation = view.rotation;

        glow.localScale = Vector3.one * (GlowSize * (1f + 0.15f * Mathf.Sin(Time.time * 40f)));
    }

    private void EmitTrailSparks(float step)
    {
        sparkDebt += step * SparksPerMeter;

        for (; sparkDebt >= 1f; sparkDebt -= 1f)
        {
            Vector3 position = visual.position - direction * UnityEngine.Random.Range(0f, step);
            EmitSpark(position, UnityEngine.Random.insideUnitSphere * 0.5f, 0.08f);
        }
    }

    private void EmitSpark(Vector3 position, Vector3 velocity, float size)
    {
        sparks.Emit(new ParticleSystem.EmitParams
        {
            position = position,
            velocity = velocity,
            startColor = Color.Lerp(color, Color.white, UnityEngine.Random.Range(0f, 0.6f)),
            startSize = size * UnityEngine.Random.Range(0.6f, 1.2f),
            startLifetime = UnityEngine.Random.Range(0.25f, 0.5f),
        }, 1);
    }

    private void CreateVisual()
    {
        PrepareGlow();

        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);
        visual.position = transform.position + handOffset;

        glow = CreateGlow("Glow", color, GlowSize, 0);
        core = CreateGlow("Core", Color.Lerp(color, Color.white, 0.85f), CoreSize, 1);

        TrailRenderer trail = visual.gameObject.AddComponent<TrailRenderer>();
        trail.sharedMaterial = glowMaterial;
        trail.time = 0.18f;
        trail.startWidth = 0.18f;
        trail.endWidth = 0f;
        trail.startColor = color;
        trail.endColor = new Color(color.r, color.g, color.b, 0f);
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        shine = visual.gameObject.AddComponent<Light>();
        shine.type = LightType.Point;
        shine.color = color;
        shine.range = 5f;
        shine.intensity = LightIntensity;

        CreateSparks();
        PlaceVisual();
    }

    private Transform CreateGlow(string objectName, Color tint, float size, int order)
    {
        SpriteRenderer picture = new GameObject(objectName).AddComponent<SpriteRenderer>();
        picture.sprite = glowSprite;
        picture.color = tint;
        picture.sortingOrder = order;
        picture.transform.SetParent(visual, false);
        picture.transform.localScale = Vector3.one * size;
        return picture.transform;
    }

    private void CreateSparks()
    {
        sparks = new GameObject("Sparks").AddComponent<ParticleSystem>();
        sparks.transform.SetParent(transform, false);

        // 저절로 나오는 입자는 끄고 EmitSpark로만 낸다.
        ParticleSystem.EmissionModule emission = sparks.emission;
        emission.enabled = false;

        ParticleSystem.MainModule main = sparks.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.SizeOverLifetimeModule size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = glowMaterial;
    }

    /// <summary>가운데가 밝고 가장자리로 갈수록 사라지는 동그란 빛. 한 번만 만들어 계속 쓴다.</summary>
    private static void PrepareGlow()
    {
        if (glowMaterial != null)
            return;

        const int size = 64;
        glowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 fromCenter = new Vector2(x + 0.5f, y + 0.5f) / size * 2f - Vector2.one;
                float alpha = Mathf.Clamp01(1f - fromCenter.magnitude);
                glowTexture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, alpha)));
            }
        }

        glowTexture.Apply();
        glowSprite = Sprite.Create(glowTexture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        glowMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = glowTexture };
    }
}
