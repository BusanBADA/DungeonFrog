using System.Collections;
using UnityEngine;

/// <summary>
/// 향신료 상자 (기획서 2.2). E를 한 번 누르면 열리고 등급에 맞는 향신료 1개가 나와 인벤토리에 들어간다.
/// 인벤토리가 가득 찼으면 향신료가 상자 위에 남아 있어 나중에 다시 주울 수 있다. 연 상자는 열린 채로 남는다.
/// 상자를 방에 놓는 일은 SpiceBoxPlacer가 한다.
/// </summary>
public class SpiceBox : MonoBehaviour, IInteractable
{
    [SerializeField] private ItemType spice = ItemType.Spice_1;

    [Header("모양")]
    [SerializeField] private GameObject closedModel;
    [SerializeField] private GameObject openModel;

    [Header("등급 표시")]
    [Tooltip("등급 색을 칠하는 판. 상자 앞과 뚜껑에 있다.")]
    [SerializeField] private Renderer[] plates;
    [Tooltip("판마다 있는 별 묶음. 안에 별이 3개 있고 등급의 수만큼 켜진다.")]
    [SerializeField] private Transform[] starRows;
    [SerializeField, Min(0f)] private float starSpacing = 0.12f;
    [Tooltip("하급, 중급, 고급")]
    [SerializeField] private Color[] gradeColors = new Color[SpiceItems.GradeCount];

    [Header("향신료가 나오는 모습")]
    [Tooltip("상자를 기준으로 한 주머니의 처음 높이와 다 올라온 높이(m)")]
    [SerializeField] private float pouchStartHeight = 0.25f;
    [SerializeField] private float pouchEndHeight = 0.75f;
    [SerializeField, Min(0.05f)] private float riseTime = 0.45f;
    [Tooltip("다 올라온 뒤 인벤토리에 들어가기까지의 시간(초)")]
    [SerializeField, Min(0f)] private float showTime = 0.45f;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private ItemPicture pouch;
    private bool isMoving;

    public ItemType Spice => spice;
    public bool IsOpen { get; private set; }

    /// <summary>향신료까지 가져가 비어 있는지</summary>
    public bool IsEmpty => IsOpen && pouch == null;

    private void Awake()
    {
        Initialize(spice);
    }

    /// <summary>상자에 든 향신료를 정하고 등급 표시를 맞춘다.</summary>
    public void Initialize(ItemType item)
    {
        spice = item;
        closedModel.SetActive(!IsOpen);
        openModel.SetActive(IsOpen);

        int grade = SpiceItems.GetGrade(spice);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor(BaseColor, gradeColors[Mathf.Clamp(grade - 1, 0, gradeColors.Length - 1)]);

        foreach (Renderer plate in plates)
            plate.SetPropertyBlock(block);

        foreach (Transform row in starRows)
        {
            for (int i = 0; i < row.childCount; i++)
            {
                Transform star = row.GetChild(i);
                star.gameObject.SetActive(i < grade);
                star.localPosition = Vector3.right * ((i - (grade - 1) * 0.5f) * starSpacing);
            }
        }
    }

    public string GetPrompt()
    {
        if (!IsOpen)
            return $"E - {ItemNames.Get(spice)} 상자 열기";

        return pouch != null && !isMoving ? $"E - {ItemNames.Get(spice)} 줍기" : null;
    }

    public void Interact(PlayerFrogInteractor player)
    {
        if (!IsOpen)
            StartCoroutine(OpenRoutine(player.Inventory));
        else if (pouch != null && !isMoving)
            Collect(player.Inventory);
    }

    private IEnumerator OpenRoutine(PlayerInventory inventory)
    {
        IsOpen = true;
        isMoving = true;
        closedModel.SetActive(false);
        openModel.SetActive(true);
        GameSoundPlayer.PlayAt(GameSound.ChestOpen, transform.position);

        pouch = ItemPicture.Create(spice, transform, transform.position + Vector3.up * pouchStartHeight,
            ItemPicture.SpiceSize);
        AlbumData.UnlockIngredient(spice);

        for (float elapsed = 0f; elapsed < riseTime; elapsed += Time.deltaTime)
        {
            float height = Mathf.SmoothStep(pouchStartHeight, pouchEndHeight, elapsed / riseTime);
            pouch.transform.position = transform.position + Vector3.up * height;
            yield return null;
        }

        pouch.transform.position = transform.position + Vector3.up * pouchEndHeight;
        yield return new WaitForSeconds(showTime);

        isMoving = false;
        Collect(inventory);
    }

    private void Collect(PlayerInventory inventory)
    {
        if (!inventory.AddItem(spice))
        {
            GameHUD.ShowMessage("인벤토리가 가득 찼습니다.");
            UISoundPlayer.Play(UISoundType.Deny);
            return;
        }

        Destroy(pouch.gameObject);
        pouch = null;
        GameSoundPlayer.Play(GameSound.Pickup);
        GameHUD.ShowMessage($"{ItemNames.Get(spice)}: 얻었습니다.");
    }
}
