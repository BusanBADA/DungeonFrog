using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// 요리를 바친 뒤 현자를 정면 아래에서 올려다보는 화면. 요리를 받아 쩝쩝 먹는 동안 보여 준다.
/// 이어지는 대사를 넘길 때마다 얼굴로 한 단계씩 다가간다(CloseIn).
/// 떨어지면 플레이어의 눈으로 바뀌어, 들어 올려졌다가 현자의 입으로 빨려 들어간다(EatPlayer).
/// 카메라를 따로 만들어 이 화면에만 그리므로 플레이어의 시점은 바뀌지 않는다.
/// 카메라 위치는 현자의 크기를 기준으로 정해서 방이나 현자의 크기가 바뀌어도 맞는다.
/// </summary>
public class SageEatView : MonoBehaviour
{
    [SerializeField] private RawImage screen;
    [SerializeField] private RectTransform dish;
    [SerializeField] private Image dishImage;
    [SerializeField] private Image toppingImage;

    [Header("카메라")]
    [Tooltip("현자 한가운데에서 카메라까지의 거리. 현자 너비의 절반이 1이다.")]
    [SerializeField, Min(1f)] private float distance = 1.75f;
    [Tooltip("현자가 있는 바닥에서 카메라까지의 높이(m)")]
    [SerializeField, Min(0.05f)] private float height = 0.3f;
    [Tooltip("바라보는 곳의 높이. 0은 현자의 맨 아래, 1은 맨 위")]
    [SerializeField, Range(0f, 1f)] private float lookHeight = 0.62f;
    [SerializeField, Range(20f, 100f)] private float fieldOfView = 75f;
    [Header("얼굴 클로즈업")]
    [Tooltip("다 다가갔을 때 현자 한가운데에서 카메라까지의 거리. 현자 너비의 절반이 1이다.")]
    [SerializeField, Min(0.5f)] private float closeDistance = 1.35f;
    [Tooltip("다 다가갔을 때 카메라의 높이. 0은 현자의 맨 아래, 1은 맨 위")]
    [SerializeField, Range(0f, 1f)] private float closeHeight = 0.5f;
    [Tooltip("다 다가갔을 때 바라보는 곳의 높이. 낮출수록 얼굴이 자막 위로 올라간다.")]
    [SerializeField, Range(0f, 1f)] private float closeLookHeight = 0.525f;
    [SerializeField, Range(20f, 100f)] private float closeFieldOfView = 32f;

    [Tooltip("결과와 보상 창이 뜬 동안 화면을 어둡게 하는 색")]
    [SerializeField] private Color dimColor = new Color(0.4f, 0.4f, 0.4f);

    [Header("먹기 (초)")]
    [Tooltip("요리를 현자의 입으로 가져가는 시간")]
    [SerializeField, Min(0.01f)] private float offerTime = 1f;
    [Tooltip("쩝쩝 소리의 길이에 맞춘다")]
    [SerializeField, Min(0.01f)] private float eatTime = 3.2f;
    [Tooltip("소리가 시작된 뒤 씹는 순간들")]
    [SerializeField] private float[] chewTimes = { 0.05f, 0.45f, 0.86f, 1.26f, 1.67f, 2.07f, 2.6f };
    [Tooltip("씹을 때 몸이 눌리는 정도")]
    [SerializeField, Range(0f, 0.3f)] private float chewSquash = 0.05f;

    [Header("화내기")]
    [SerializeField, Min(0.01f)] private float rageTime = 0.8f;
    [Tooltip("화면이 흔들리는 거리(m)")]
    [SerializeField, Min(0f)] private float rageShake = 0.06f;
    [Tooltip("몸이 부푸는 정도")]
    [SerializeField, Range(0f, 0.3f)] private float rageSwell = 0.08f;

    // 한 프레임에 빨려 들어가는 최대 시간(초)
    private const float MaxSuckStep = 0.05f;

    [Header("플레이어를 잡아먹기")]
    [Tooltip("입의 높이. 0은 현자의 맨 아래, 1은 맨 위")]
    [SerializeField, Range(0f, 1f)] private float mouthHeight = 0.555f;
    [Tooltip("현자 한가운데에서 입까지의 거리. 현자 너비의 절반이 1이다.")]
    [SerializeField, Min(0f)] private float mouthDistance = 0.8f;
    [Tooltip("들어 올려졌을 때 현자 한가운데에서 플레이어까지의 거리. 현자 너비의 절반이 1이다.")]
    [SerializeField, Min(1f)] private float liftDistance = 1.9f;
    [Tooltip("들어 올려졌을 때 플레이어의 눈이 입보다 높은 정도(m)")]
    [SerializeField] private float liftHeight = 1.1f;
    [Tooltip("현자가 화를 낸 뒤 들어 올려지기 전까지의 시간(초)")]
    [SerializeField, Min(0f)] private float liftDelay = 0.3f;
    [Tooltip("위로 스윽 들어 올려지는 시간(초)")]
    [SerializeField, Min(0.01f)] private float liftTime = 1.6f;
    [Tooltip("공중에 떠 있는 시간(초)")]
    [SerializeField, Min(0f)] private float hoverTime = 0.35f;
    [Tooltip("입으로 훅 빨려 들어가는 시간(초)")]
    [SerializeField, Min(0.01f)] private float suckTime = 0.45f;
    [Tooltip("입에 닿는 순간의 시야각. 줄일수록 입이 더 빨리 화면을 채운다.")]
    [SerializeField, Range(20f, 100f)] private float suckFieldOfView = 45f;
    [Tooltip("화면이 까매진 뒤 꿀꺽 삼키는 소리가 끝날 때까지 기다리는 시간(초)")]
    [SerializeField, Min(0f)] private float swallowTime = 1.9f;

    private Camera view;
    private RenderTexture picture;

    private Pose widePose;
    private Pose closePose;
    private float closeness; // 0 온몸, 1 얼굴
    private float closeFrom;
    private float closeTo;
    private float closeTime;
    private float closeElapsed;
    private Vector3 shake;

    private Vector3 bodyCenter;
    private Vector3 bodyFront;
    private Vector3 mouth;
    private float bodyRadius;
    private Transform eye; // 플레이어의 눈으로 보는 동안에만 있다.
    private Quaternion eyeRotation;
    private float eyeFieldOfView;
    private bool isSwallowed;

    private void OnDestroy()
    {
        Release();
    }

    private void LateUpdate()
    {
        if (view == null)
            return;

        if (eye != null)
        {
            view.fieldOfView = eyeFieldOfView;
            view.transform.SetPositionAndRotation(eye.position + shake, eyeRotation);
            return;
        }

        closeElapsed += Time.unscaledDeltaTime;
        float progress = closeTime > 0f ? Mathf.Clamp01(closeElapsed / closeTime) : 1f;
        closeness = Mathf.Lerp(closeFrom, closeTo, Mathf.SmoothStep(0f, 1f, progress));

        view.fieldOfView = Mathf.Lerp(fieldOfView, closeFieldOfView, closeness);
        view.transform.SetPositionAndRotation(
            Vector3.Lerp(widePose.position, closePose.position, closeness) + shake,
            Quaternion.Slerp(widePose.rotation, closePose.rotation, closeness));
    }

    /// <summary>time초 동안 얼굴로 다가간다. amount는 0이면 처음 화면, 1이면 얼굴이 꽉 차는 화면.</summary>
    public void CloseIn(float amount, float time)
    {
        closeFrom = closeness;
        closeTo = amount;
        closeTime = time;
        closeElapsed = 0f;
    }

    /// <summary>요리를 받아 다 먹을 때까지 기다린다. 게임 시간이 멈춰 있어도 진행된다.</summary>
    public IEnumerator Play(Frog frog, ItemType dishItem, IReadOnlyList<ItemType> ingredients)
    {
        Show(frog);
        DishRecipes.ShowPicture(dishItem, ingredients, dishImage, toppingImage);
        dish.gameObject.SetActive(true);

        Vector2 from = new Vector2(0f, -400f);
        Vector2 mouth = Vector2.zero;

        for (float time = 0f; time < offerTime; time += Time.unscaledDeltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, time / offerTime);
            dish.anchoredPosition = Vector2.Lerp(from, mouth, progress);
            dish.localScale = Vector3.one * Mathf.Lerp(1f, 0.45f, progress);
            yield return null;
        }

        dish.gameObject.SetActive(false);
        GameSoundPlayer.Play(GameSound.SageMunch);

        Transform body = frog.transform;
        Vector3 bodyScale = body.localScale;

        for (float time = 0f; time < eatTime; time += Time.unscaledDeltaTime)
        {
            float squash = GetSquash(time) * chewSquash;
            body.localScale = Vector3.Scale(bodyScale, new Vector3(1f + squash, 1f - squash, 1f + squash));
            yield return null;
        }

        body.localScale = bodyScale;
    }

    /// <summary>몸을 부풀리고 화면을 흔든다. 끝나기 전에 대사를 넘겨도 원래대로 돌아온다.</summary>
    public void Rage(Frog frog)
    {
        StartCoroutine(RageRoutine(frog.transform));
    }

    private IEnumerator RageRoutine(Transform body)
    {
        Vector3 bodyScale = body.localScale;

        for (float time = 0f; time < rageTime; time += Time.unscaledDeltaTime)
        {
            float strength = 1f - time / rageTime;
            body.localScale = bodyScale * (1f + rageSwell * Mathf.Sin(Mathf.PI * time / rageTime));
            shake = Random.insideUnitSphere * (rageShake * strength);
            yield return null;
        }

        body.localScale = bodyScale;
        shake = Vector3.zero;
    }

    /// <summary>
    /// 플레이어를 들어 올렸다가 입으로 빨아들이고, 까만 화면에서 꿀꺽 소리가 끝날 때까지 기다린다.
    /// 플레이어는 위치만 옮기고, 화면이 까매지면 제자리로 돌려놓는다. 게임 시간이 멈춰 있어도 진행된다.
    /// </summary>
    public IEnumerator EatPlayer()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        CharacterController body = player.GetComponent<CharacterController>();
        Camera playerCamera = player.GetComponentInChildren<Camera>();
        Vector3 home = player.transform.position;

        // 켜 두면 옮긴 위치를 되돌리거나 벽에 걸린다.
        player.enabled = false;
        body.enabled = false;

        eye = playerCamera.transform;
        Vector3 toBody = home - eye.position;
        Vector3 start = eye.position;
        Quaternion startRotation = eye.rotation;
        eyeRotation = startRotation;
        eyeFieldOfView = playerCamera.fieldOfView;

        yield return new WaitForSecondsRealtime(liftDelay);

        // 현자의 옆에 서 있었어도 몸을 뚫지 않게, 현자를 중심으로 돌면서 얼굴 앞으로 간다.
        Vector3 fromCenter = Vector3.ProjectOnPlane(start - bodyCenter, Vector3.up);
        float startAngle = Vector3.SignedAngle(bodyFront, fromCenter, Vector3.up);

        for (float time = 0f; time < liftTime; time += Time.unscaledDeltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, time / liftTime);
            Vector3 direction = Quaternion.AngleAxis(startAngle * (1f - progress), Vector3.up) * bodyFront;
            Vector3 place = bodyCenter +
                direction * Mathf.Lerp(fromCenter.magnitude, bodyRadius * liftDistance, progress);
            place.y = Mathf.Lerp(start.y, mouth.y + liftHeight, progress);

            player.transform.position = place + toBody;
            eyeRotation = Quaternion.Slerp(startRotation, Quaternion.LookRotation(mouth - place), progress);
            yield return null;
        }

        Vector3 lifted = bodyCenter + bodyFront * (bodyRadius * liftDistance);
        lifted.y = mouth.y + liftHeight;
        player.transform.position = lifted + toBody;
        eyeRotation = Quaternion.LookRotation(mouth - lifted);

        yield return new WaitForSecondsRealtime(hoverTime);

        float startFieldOfView = eyeFieldOfView;

        // 점점 빨라지다가 입에 닿는 순간 화면이 까매진다. 잠깐 버벅여도 이 장면을 건너뛰지 않게 한다.
        for (float time = 0f; time < suckTime; time += Mathf.Min(Time.unscaledDeltaTime, MaxSuckStep))
        {
            float progress = Mathf.Pow(time / suckTime, 3f);
            player.transform.position = Vector3.Lerp(lifted, mouth, progress) + toBody;
            eyeFieldOfView = Mathf.Lerp(startFieldOfView, suckFieldOfView, progress);
            screen.color = Color.Lerp(Color.white, Color.black, Mathf.InverseLerp(0.8f, 1f, progress));
            yield return null;
        }

        isSwallowed = true;
        screen.texture = null;
        screen.color = Color.black;
        eye = null;
        Release();

        player.transform.position = home;
        body.enabled = true;
        player.enabled = true;

        GameSoundPlayer.Play(GameSound.SageEat);
        yield return new WaitForSecondsRealtime(swallowTime);
    }

    /// <summary>결과 글자가 잘 보이게 어둡게 한다. 현자는 뒤에 그대로 보인다. 잡아먹힌 뒤에는 까만 화면 그대로다.</summary>
    public void Dim()
    {
        if (!isSwallowed)
            screen.color = dimColor;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
        Release();
    }

    private void Release()
    {
        if (view != null)
            Destroy(view.gameObject);

        if (picture != null)
        {
            picture.Release();
            Destroy(picture);
        }

        view = null;
        picture = null;
    }

    private void Show(Frog frog)
    {
        Hide();

        PlayerController player = FindFirstObjectByType<PlayerController>();
        Camera playerCamera = player.GetComponentInChildren<Camera>();

        view = new GameObject("SageEatCamera").AddComponent<Camera>();
        view.CopyFrom(playerCamera);
        view.fieldOfView = fieldOfView;
        view.nearClipPlane = 0.05f;

        UniversalAdditionalCameraData from = playerCamera.GetUniversalAdditionalCameraData();
        UniversalAdditionalCameraData to = view.GetUniversalAdditionalCameraData();
        to.renderPostProcessing = from.renderPostProcessing;
        to.antialiasing = from.antialiasing;

        picture = new RenderTexture(Screen.width, Screen.height, 24);
        view.targetTexture = picture;
        Place(frog);
        closeness = 0f;
        isSwallowed = false;
        shake = Vector3.zero;
        CloseIn(0f, 0f);
        LateUpdate();

        screen.texture = picture;
        screen.color = Color.white;
        gameObject.SetActive(true);
    }

    private void Place(Frog frog)
    {
        Bounds body = frog.GetComponentInChildren<Renderer>().bounds;
        Vector3 front = frog.Front;
        float radius = Mathf.Max(body.extents.x, body.extents.z);
        Vector3 place = body.center + front * (radius * distance);

        // 현자의 발밑 받침대나 바닥보다 아래로 내려가지 않게 한다.
        place.y = GetFloorHeight(place, body, frog) + height;

        widePose = LookAt(place, body, lookHeight);

        Vector3 closePlace = body.center + front * (radius * closeDistance);
        closePlace.y = Mathf.Lerp(body.min.y, body.max.y, closeHeight);
        closePose = LookAt(closePlace, body, closeLookHeight);

        bodyCenter = body.center;
        bodyFront = front;
        bodyRadius = radius;
        mouth = body.center + front * (radius * mouthDistance);
        mouth.y = Mathf.Lerp(body.min.y, body.max.y, mouthHeight);
    }

    private static Pose LookAt(Vector3 place, Bounds body, float height)
    {
        Vector3 target = new Vector3(body.center.x, Mathf.Lerp(body.min.y, body.max.y, height), body.center.z);
        return new Pose(place, Quaternion.LookRotation(target - place));
    }

    private static float GetFloorHeight(Vector3 place, Bounds body, Frog frog)
    {
        float floor = body.min.y;
        bool found = false;

        foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(place.x, body.center.y, place.z), Vector3.down,
                     body.size.y + 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(frog.transform) ||
                hit.collider.GetComponentInParent<PlayerController>() != null ||
                found && hit.point.y <= floor)
                continue;

            floor = hit.point.y;
            found = true;
        }

        return floor;
    }

    // 씹는 순간에 1까지 눌렸다가 0으로 돌아온다.
    private float GetSquash(float time)
    {
        const float chewLength = 0.3f;

        foreach (float chew in chewTimes)
        {
            if (time >= chew && time < chew + chewLength)
                return Mathf.Sin((time - chew) / chewLength * Mathf.PI);
        }

        return 0f;
    }
}
