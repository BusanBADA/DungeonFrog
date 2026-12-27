using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 1인칭 손을 보여 주고 코드로 움직인다 (기획서 7.4).
/// 오른손의 검은 계속 들고 다니고, 고른 재료는 왼손에 든다. 채집할 때는 둘 다 내리고 빈 두 손을 뻗는다.
/// 보여 주기만 하며 공격 판정, 채집, 섭취의 규칙은 각 스크립트가 그대로 처리한다.
/// </summary>
public class PlayerHands : MonoBehaviour
{
    [Serializable]
    private struct HandPose
    {
        [Tooltip("눈에서 본 위치(m). x는 오른쪽, y는 위, z는 앞")]
        public Vector3 position;
        public Vector3 rotation;

        public HandPose(Vector3 position, Vector3 rotation)
        {
            this.position = position;
            this.rotation = rotation;
        }

        public static HandPose Lerp(HandPose from, HandPose to, float t)
        {
            return new HandPose(
                Vector3.LerpUnclamped(from.position, to.position, t),
                Quaternion.SlerpUnclamped(Quaternion.Euler(from.rotation), Quaternion.Euler(to.rotation), t).eulerAngles);
        }
    }

    /// <summary>화면에 나왔다 들어가는 손 하나.</summary>
    private class Hand
    {
        public Transform root;
        public float shown;

        public bool IsHidden => shown <= 0f;

        public void MoveTowards(bool show, float seconds)
        {
            shown = Mathf.MoveTowards(shown, show ? 1f : 0f, GetDeltaTime() / Mathf.Max(0.01f, seconds));

            if (root.gameObject.activeSelf == IsHidden)
                root.gameObject.SetActive(!IsHidden);
        }

        // 심사처럼 게임 시간이 멈춘 동안에도 손을 내릴 수 있게 한다.
        private static float GetDeltaTime()
        {
            return Time.timeScale > 0f ? Time.deltaTime : Time.unscaledDeltaTime;
        }

        public void Place(HandPose pose, Vector3 offset, HandPose hidden)
        {
            float t = 1f - Mathf.SmoothStep(0f, 1f, shown);
            root.localPosition = pose.position + offset + hidden.position * t;
            root.localRotation = Quaternion.Euler(hidden.rotation * t) * Quaternion.Euler(pose.rotation);
        }
    }

    [Header("모델")]
    [SerializeField] private GameObject swordHandPrefab;
    [Tooltip("왼손 모델. 오른손은 이것을 좌우로 뒤집어 쓴다.")]
    [SerializeField] private GameObject emptyHandPrefab;
    [Tooltip("재료의 3D 모델 목록을 가져올 프리팹. 모델이 없는 재료는 2D 그림으로 든다.")]
    [SerializeField] private WorldItem worldItemPrefab;
    [Tooltip("손 전체를 눈 쪽으로 당기는 비율. 화면에 보이는 크기는 그대로이고, 작을수록 벽을 뚫지 않는다.")]
    [SerializeField, Range(0.1f, 1f)] private float viewScale = 0.35f;

    [Header("자세")]
    [SerializeField] private HandPose swordPose = new HandPose(new Vector3(0.37f, -0.29f, 0.62f), new Vector3(46f, -14f, 6f));
    [SerializeField] private HandPose holdPose = new HandPose(new Vector3(-0.41f, -0.21f, 0.6f), new Vector3(-18f, 22f, -6f));
    [Tooltip("채집하는 왼손. 오른손은 좌우로 뒤집은 자리에 놓인다.")]
    [SerializeField] private HandPose gatherPose = new HandPose(new Vector3(-0.18f, -0.165f, 0.6f), new Vector3(-40f, 12f, -65f));
    [Tooltip("요리를 받치는 오른손. 왼손 기준이라 x가 음수면 화면 오른쪽이다.")]
    [SerializeField] private HandPose dishPose = new HandPose(new Vector3(-0.42f, -0.225f, 0.55f), new Vector3(-18f, 30f, -6f));
    [Tooltip("먹을 때 왼손이 가는 자리")]
    [SerializeField] private HandPose eatPose = new HandPose(new Vector3(-0.2f, -0.15f, 0.5f), new Vector3(-35f, 40f, -10f));
    [Tooltip("집어넣었을 때 원래 자리에서 옮겨지는 양")]
    [SerializeField] private HandPose hiddenOffset = new HandPose(new Vector3(0f, -0.6f, -0.1f), new Vector3(35f, 0f, 0f));

    [Header("시간(초)")]
    [SerializeField, Min(0.01f)] private float raiseTime = 0.28f;
    [SerializeField, Min(0.01f)] private float lowerTime = 0.18f;

    [Header("공격")]
    [SerializeField, Min(0.05f)] private float attackTime = 0.45f;
    [Tooltip("뒤로 당긴 자세")]
    [SerializeField] private HandPose windupPose = new HandPose(new Vector3(0.4f, -0.16f, 0.52f), new Vector3(-5f, 5f, -25f));
    [Tooltip("휘두른 자세")]
    [SerializeField] private HandPose swingPose = new HandPose(new Vector3(0.36f, -0.3f, 0.58f), new Vector3(75f, -40f, 15f));

    [Header("채집")]
    [Tooltip("만지작거리는 폭(m)")]
    [SerializeField, Min(0f)] private float gatherTouch = 0.022f;
    [Tooltip("만지작거리며 손목이 도는 각도")]
    [SerializeField, Min(0f)] private float gatherTwist = 7f;
    [Tooltip("1초에 만지작거리는 횟수")]
    [SerializeField, Min(0f)] private float gatherSpeed = 1.1f;

    [Header("손에 든 재료")]
    [Tooltip("재료의 가장 긴 쪽 길이(m)")]
    [SerializeField, Min(0.01f)] private float itemSize = 0.16f;
    [Tooltip("다 먹었을 때 재료가 줄어드는 크기")]
    [SerializeField, Range(0f, 1f)] private float eatenSize = 0.25f;

    [Header("흔들림")]
    [SerializeField, Min(0f)] private float walkSway = 0.012f;
    [Tooltip("1m를 걷는 동안 흔들리는 빠르기")]
    [SerializeField, Min(0f)] private float swayPerMeter = 1.6f;
    [Tooltip("점프하고 착지할 때 손이 밀리는 정도")]
    [SerializeField, Min(0f)] private float jumpSway = 0.008f;

    // 이보다 많이 채웠으면 취소가 아니라 채집을 마친 것으로 본다.
    private const float GatherDone = 0.95f;
    private const float FinishTime = 0.35f;

    private readonly Hand sword = new Hand();
    private readonly Hand hold = new Hand();
    private readonly Hand gatherLeft = new Hand();
    private readonly Hand gatherRight = new Hand();
    private readonly Hand dish = new Hand();
    private readonly List<Renderer> renderers = new List<Renderer>();

    private Camera view;
    private PlayerController controller;
    private CharacterController body;
    private PlayerHealth health;
    private PlayerInventory inventory;
    private PlayerCombat combat;
    private PlayerEating eating;
    private PlayerGathering gathering;
    private HeldDishView heldDish;

    private Transform item;
    private ItemType shownItem;
    private int shownIndex = -1;
    private float itemScale = 1f;

    private float attackElapsed = float.PositiveInfinity;
    private float eatAmount;
    private float gatherTime;
    private float gatherProgress;
    private float finishElapsed = float.PositiveInfinity;
    private bool finishedGather;

    private Vector3 lastPosition;
    private float walked;
    private float swayAmount;
    private float jumpOffset;
    private float jumpVelocity;

    private void Start()
    {
        view = GetComponentInChildren<Camera>();
        controller = GetComponent<PlayerController>();
        body = GetComponent<CharacterController>();
        health = GetComponent<PlayerHealth>();
        inventory = GetComponent<PlayerInventory>();
        combat = GetComponent<PlayerCombat>();
        eating = GetComponent<PlayerEating>();
        gathering = GetComponent<PlayerGathering>();
        heldDish = GetComponent<HeldDishView>();
        lastPosition = transform.position;

        Transform rig = CreateHolder("Hands", view.transform, Vector3.one * viewScale);
        Transform mirror = CreateHolder("Mirrored", rig, new Vector3(-1f, 1f, 1f));

        CreateHand(sword, swordHandPrefab, rig);
        CreateHand(hold, emptyHandPrefab, rig);
        CreateHand(gatherLeft, emptyHandPrefab, rig);
        CreateHand(gatherRight, emptyHandPrefab, mirror);
        CreateHand(dish, emptyHandPrefab, mirror);
        RefreshRenderers();

        combat.OnAttacked += PlayAttack;
    }

    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += ShowOnlyToPlayer;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= ShowOnlyToPlayer;
    }

    private void OnDestroy()
    {
        if (combat != null)
            combat.OnAttacked -= PlayAttack;
    }

    private void LateUpdate()
    {
        // 죽었거나 현자에게 잡아먹히는 동안에는 손을 보이지 않는다.
        bool isActive = !health.IsDead && controller.enabled;
        bool isGathering = isActive && gathering != null && gathering.IsGathering;
        bool isHoldingDish = isActive && heldDish != null && heldDish.IsHolding;
        bool isFree = isActive && !isGathering && !isHoldingDish;

        Vector3 sway = UpdateSway();

        UpdateGather(isGathering, isActive && !isHoldingDish, sway);
        UpdateSword(isFree && finishElapsed >= FinishTime, sway);
        UpdateHold(isFree && finishElapsed >= FinishTime, sway);

        dish.MoveTowards(isHoldingDish, isHoldingDish ? raiseTime : lowerTime);
        dish.Place(dishPose, new Vector3(-sway.x, sway.y, sway.z), hiddenOffset);
    }

    private void PlayAttack()
    {
        attackElapsed = 0f;
    }

    private void UpdateSword(bool show, Vector3 sway)
    {
        sword.MoveTowards(show, show ? raiseTime : lowerTime);
        attackElapsed += Time.deltaTime;

        sword.Place(GetSwordPose(attackElapsed / attackTime), sway, hiddenOffset);
    }

    /// <summary>
    /// 짧게 당겼다가 비스듬히 휘두르고 돌아온다. 피해는 누르는 순간 들어가므로 당기는 시간을 짧게 둔다.
    /// </summary>
    private HandPose GetSwordPose(float t)
    {
        const float windupEnd = 0.14f;
        const float swingEnd = 0.36f;
        const float holdEnd = 0.46f;

        if (t >= 1f)
            return swordPose;

        if (t < windupEnd)
            return HandPose.Lerp(swordPose, windupPose, Mathf.SmoothStep(0f, 1f, t / windupEnd));

        if (t < swingEnd)
        {
            float swing = (t - windupEnd) / (swingEnd - windupEnd);
            return HandPose.Lerp(windupPose, swingPose, 1f - (1f - swing) * (1f - swing));
        }

        if (t < holdEnd)
            return swingPose;

        return HandPose.Lerp(swingPose, swordPose, Mathf.SmoothStep(0f, 1f, (t - holdEnd) / (1f - holdEnd)));
    }

    private void UpdateHold(bool canShow, Vector3 sway)
    {
        ItemType selected = inventory.SelectedItem;
        bool isSame = selected == shownItem && inventory.SelectedIndex == shownIndex;

        // 다른 재료를 고르면 손을 내렸다가 바꿔서 올린다.
        if (!isSame && hold.IsHidden)
        {
            SetItem(selected);
            shownIndex = inventory.SelectedIndex;
            isSame = true;
        }

        // 먹거나 버려서 칸이 비었으면 재료만 바로 없앤다.
        if (!isSame && item != null && inventory.SelectedIndex == shownIndex && selected == ItemType.None)
            SetItem(ItemType.None);

        bool show = canShow && isSame && shownItem != ItemType.None;
        hold.MoveTowards(show, show ? raiseTime : lowerTime);

        bool isEating = eating.IsEating;
        eatAmount = Mathf.MoveTowards(eatAmount, isEating ? 1f : 0f, Time.deltaTime / 0.3f);

        HandPose pose = HandPose.Lerp(holdPose, eatPose, Mathf.SmoothStep(0f, 1f, eatAmount));
        Vector3 chew = Vector3.up * (Mathf.Sin(Time.time * 9f) * 0.008f * eatAmount);
        hold.Place(pose, sway + chew, hiddenOffset);

        if (item == null)
            return;

        // 취소하면 원래 크기로 돌아온다.
        itemScale = isEating
            ? Mathf.Lerp(1f, eatenSize, eating.Progress)
            : Mathf.MoveTowards(itemScale, 1f, Time.deltaTime * 4f);
        item.localScale = Vector3.one * itemScale;
    }

    private void UpdateGather(bool isGathering, bool canFinish, Vector3 sway)
    {
        if (isGathering)
        {
            gatherTime = gatherProgress > 0f ? gatherTime + Time.deltaTime : 0f;
            gatherProgress = Mathf.Max(gathering.Progress, 0.0001f);
            finishElapsed = 0f;
        }
        else if (gatherProgress > 0f)
        {
            finishedGather = gatherProgress >= GatherDone;
            gatherProgress = 0f;
            finishElapsed = 0f;
        }
        else
            finishElapsed += Time.deltaTime;

        // 다 채우면 손을 위로 들고, 취소되면 뒤로 짧게 튕긴 다음 내린다.
        bool isFinishing = !isGathering && canFinish && finishElapsed < FinishTime * 0.6f;
        bool show = isGathering || isFinishing;
        gatherLeft.MoveTowards(show, show ? raiseTime : lowerTime);
        gatherRight.MoveTowards(show, show ? raiseTime : lowerTime);

        if (gatherLeft.IsHidden)
            return;

        Vector3 finish = Vector3.zero;

        if (!isGathering)
        {
            float t = Mathf.Sin(Mathf.Clamp01(finishElapsed / (FinishTime * 0.6f)) * Mathf.PI * 0.5f);
            finish = (finishedGather ? new Vector3(0f, 0.035f, -0.07f) : new Vector3(-0.03f, 0f, -0.09f)) * t;
        }

        // 두 손을 조금 어긋나게 움직여야 기계처럼 보이지 않는다.
        PlaceGatherHand(gatherLeft, 0f, sway + finish);
        PlaceGatherHand(gatherRight, 1.9f, new Vector3(-sway.x, sway.y, sway.z) + finish);
    }

    private void PlaceGatherHand(Hand hand, float phase, Vector3 offset)
    {
        float angle = gatherTime * gatherSpeed * Mathf.PI * 2f + phase;
        float touch = Mathf.Sin(angle);
        float rub = Mathf.Sin(angle * 0.5f + phase);

        HandPose pose = gatherPose;
        pose.position += new Vector3(touch, rub * 0.7f, touch * 0.5f) * gatherTouch;
        pose.rotation += new Vector3(rub * 0.6f, touch, rub) * gatherTwist;
        hand.Place(pose, offset, hiddenOffset);
    }

    /// <summary>걸을 때의 흔들림과 점프, 착지의 튕김.</summary>
    private Vector3 UpdateSway()
    {
        float deltaTime = Mathf.Min(Time.deltaTime, 0.05f);
        Vector3 moved = transform.position - lastPosition;
        lastPosition = transform.position;

        if (deltaTime <= 0f)
            return GetSway();

        float rise = body.isGrounded ? 0f : Mathf.Clamp(moved.y / deltaTime, -8f, 8f);
        moved.y = 0f;

        // 방을 옮기듯 순간 이동한 거리는 걸은 것으로 치지 않는다.
        float distance = Mathf.Min(moved.magnitude, 1f);
        walked += distance;
        bool isWalking = body.isGrounded && distance > 0.001f;
        swayAmount = Mathf.MoveTowards(swayAmount, isWalking ? walkSway : 0f, walkSway * 5f * deltaTime);

        float pull = (-rise * jumpSway - jumpOffset) * 180f - jumpVelocity * 16f;
        jumpVelocity += pull * deltaTime;
        jumpOffset += jumpVelocity * deltaTime;

        return GetSway();
    }

    private Vector3 GetSway()
    {
        float angle = walked * swayPerMeter;
        return new Vector3(Mathf.Sin(angle) * swayAmount, jumpOffset - Mathf.Abs(Mathf.Cos(angle)) * swayAmount, 0f);
    }

    /// <summary>손바닥 위에 재료를 올린다. 3D 모델이 없으면 2D 그림이다.</summary>
    private void SetItem(ItemType type)
    {
        if (item != null)
        {
            // Destroy는 프레임 끝에 되므로 먼저 떼어 놓아야 아래에서 다시 세지 않는다.
            item.gameObject.SetActive(false);
            item.SetParent(null);
            Destroy(item.gameObject);
            item = null;
        }

        shownItem = type;
        itemScale = 1f;

        if (type != ItemType.None)
        {
            Transform palm = hold.root.Find("Palm");
            item = CreateHolder("Item", palm != null ? palm : hold.root, Vector3.one);
            GameObject model = worldItemPrefab != null ? worldItemPrefab.FindModel(type) : null;

            if (model != null)
                CreateModel(model);
            else
                CreatePicture(AlbumData.FindIngredientIcon(type));
        }

        RefreshRenderers();
    }

    private void CreateModel(GameObject prefab)
    {
        GameObject model = Instantiate(prefab, item, false);
        Renderer shape = model.GetComponentInChildren<Renderer>();

        foreach (Collider part in model.GetComponentsInChildren<Collider>())
            Destroy(part);

        if (shape == null)
            return;

        // 크기를 맞춘다. 재료 프리팹은 기준점이 바닥 가운데라 그대로 손바닥에 놓인다.
        Bounds bounds = GetLocalBounds(shape);
        model.transform.localScale *= itemSize / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
    }

    private Bounds GetLocalBounds(Renderer shape)
    {
        Matrix4x4 toItem = item.worldToLocalMatrix * shape.transform.localToWorldMatrix;
        Bounds local = shape.localBounds;
        Bounds bounds = new Bounds(toItem.MultiplyPoint3x4(local.center), Vector3.zero);

        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1);
            bounds.Encapsulate(toItem.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, corner)));
        }

        return bounds;
    }

    private void CreatePicture(Sprite sprite)
    {
        if (sprite == null)
            return;

        SpriteRenderer picture = new GameObject("Picture").AddComponent<SpriteRenderer>();
        picture.sprite = sprite;
        picture.transform.SetParent(item, false);

        Vector3 size = sprite.bounds.size;
        float scale = itemSize / Mathf.Max(size.x, size.y);
        picture.transform.localScale = Vector3.one * scale;

        // 그림 둘레의 빈 여백만큼 내려야 손에서 떠 보이지 않는다.
        picture.transform.localPosition = Vector3.up * (size.y * scale * 0.36f);

        // 들었을 때의 자세에서 그림이 화면을 똑바로 보게 한다.
        Quaternion palmRotation = Quaternion.Inverse(hold.root.rotation) * item.rotation;
        item.localRotation *= Quaternion.Inverse(Quaternion.Euler(holdPose.rotation) * palmRotation);
    }

    private void CreateHand(Hand hand, GameObject prefab, Transform parent)
    {
        hand.root = Instantiate(prefab, parent, false).transform;
        hand.root.gameObject.SetActive(false);
    }

    private static Transform CreateHolder(string objectName, Transform parent, Vector3 scale)
    {
        Transform holder = new GameObject(objectName).transform;
        holder.SetParent(parent, false);
        holder.localScale = scale;
        return holder;
    }

    private void RefreshRenderers()
    {
        renderers.Clear();

        foreach (Hand hand in new[] { sword, hold, gatherLeft, gatherRight, dish })
            renderers.AddRange(hand.root.GetComponentsInChildren<Renderer>(true));

        foreach (Renderer part in renderers)
            part.shadowCastingMode = ShadowCastingMode.Off;
    }

    // 현자가 먹는 장면처럼 다른 카메라로 찍는 화면에는 손이 떠 보이지 않게 한다.
    private void ShowOnlyToPlayer(ScriptableRenderContext context, Camera rendering)
    {
        foreach (Renderer part in renderers)
        {
            if (part != null)
                part.forceRenderingOff = rendering != view;
        }
    }
}
