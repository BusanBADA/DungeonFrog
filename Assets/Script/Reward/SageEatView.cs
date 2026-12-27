using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// 요리를 바친 뒤 현자를 정면 아래에서 올려다보는 화면. 요리를 받아 쩝쩝 먹는 동안 보여 준다.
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

    private Camera view;
    private RenderTexture picture;

    private void OnDestroy()
    {
        Release();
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
        Transform eye = view.transform;
        Vector3 bodyScale = body.localScale;
        Vector3 eyePosition = eye.position;

        for (float time = 0f; time < rageTime; time += Time.unscaledDeltaTime)
        {
            float strength = 1f - time / rageTime;
            body.localScale = bodyScale * (1f + rageSwell * Mathf.Sin(Mathf.PI * time / rageTime));
            eye.position = eyePosition + Random.insideUnitSphere * (rageShake * strength);
            yield return null;
        }

        body.localScale = bodyScale;
        eye.position = eyePosition;
    }

    /// <summary>결과 글자가 잘 보이게 어둡게 한다. 현자는 뒤에 그대로 보인다.</summary>
    public void Dim()
    {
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
        Place(view.transform, frog);

        screen.texture = picture;
        screen.color = Color.white;
        gameObject.SetActive(true);
    }

    private void Place(Transform eye, Frog frog)
    {
        Bounds body = frog.GetComponentInChildren<Renderer>().bounds;
        Vector3 front = frog.Front;
        float radius = Mathf.Max(body.extents.x, body.extents.z);
        Vector3 place = body.center + front * (radius * distance);

        // 현자의 발밑 받침대나 바닥보다 아래로 내려가지 않게 한다.
        place.y = GetFloorHeight(place, body, frog) + height;

        eye.position = place;
        eye.LookAt(new Vector3(body.center.x, Mathf.Lerp(body.min.y, body.max.y, lookHeight), body.center.z));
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
