using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>세이브 파일 3개 중 하나를 고르는 팝업 (기획서 1.6의 UI_FILE_SELECT)</summary>
public class FileSelectUI : MonoBehaviour
{
    [Serializable]
    private struct Slot
    {
        public Button selectButton;
        public TMP_Text label;
        public Button deleteButton;
    }

    [SerializeField] private string gameSceneName = "Dungeon";

    [Header("파일 선택")]
    [SerializeField] private Button openButton;
    [SerializeField] private GameObject panel;
    [SerializeField] private Slot[] slots;
    [SerializeField] private Button backButton;

    [Header("삭제 확인")]
    [SerializeField] private GameObject deletePanel;
    [SerializeField] private TMP_Text deleteText;
    [SerializeField] private Button deleteYesButton;
    [SerializeField] private Button deleteNoButton;

    private int deletingSlot;

    private void Awake()
    {
        openButton.onClick.AddListener(Open);
        backButton.onClick.AddListener(Close);
        deleteYesButton.onClick.AddListener(ConfirmDelete);
        deleteNoButton.onClick.AddListener(CancelDelete);

        for (int i = 0; i < slots.Length; i++)
        {
            int slot = i;
            slots[i].selectButton.onClick.AddListener(() => Select(slot));
            slots[i].deleteButton.onClick.AddListener(() => AskDelete(slot));
        }

        panel.SetActive(false);
        deletePanel.SetActive(false);
    }

    private void Update()
    {
        if (!panel.activeSelf || Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        if (deletePanel.activeSelf)
            CancelDelete();
        else
            Close();
    }

    private void Open()
    {
        // Play 버튼이 선택된 색으로 남지 않게 한다.
        EventSystem.current.SetSelectedGameObject(null);
        Refresh();
        deletePanel.SetActive(false);
        panel.SetActive(true);
    }

    private void Close()
    {
        panel.SetActive(false);
    }

    private void Refresh()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            SaveSlotState state = SaveSystem.Read(i, out SaveData data);

            slots[i].label.text = $"파일 {i + 1}\n{Describe(state, data)}";
            slots[i].selectButton.interactable = state != SaveSlotState.Broken;
            slots[i].deleteButton.gameObject.SetActive(state != SaveSlotState.Empty);
        }
    }

    private static string Describe(SaveSlotState state, SaveData data)
    {
        switch (state)
        {
            case SaveSlotState.Ready: return $"{GetStageName(data.stage_id)}  {data.saved_at}";
            case SaveSlotState.Broken: return "읽을 수 없는 파일";
            default: return "비어 있음";
        }
    }

    private static string GetStageName(string stageId)
    {
        switch (stageId)
        {
            case "BG_STAGE_01": return "스테이지 1";
            case "BG_STAGE_02": return "스테이지 2";
            case "BG_STAGE_03": return "스테이지 3";
            default: return stageId;
        }
    }

    private void Select(int slot)
    {
        bool isNewGame = SaveSystem.Read(slot, out _) == SaveSlotState.Empty;

        if (!SaveSystem.Select(slot))
        {
            Refresh();
            return;
        }

        UIFocus.Reset();

        // 빈 파일로 새로 시작할 때만 인트로를 보여 준다.
        if (isNewGame)
            IntroCutscene.Play(EnterStage);
        else
            EnterStage();
    }

    private void EnterStage()
    {
        UIFocus.Reset();
        LoadingScreen.Load(gameSceneName);
    }

    private void AskDelete(int slot)
    {
        deletingSlot = slot;
        deleteText.text = $"파일 {slot + 1}의 내용을 삭제할까요?\n삭제하면 되돌릴 수 없습니다.";
        deletePanel.SetActive(true);
    }

    private void ConfirmDelete()
    {
        SaveSystem.Delete(deletingSlot);
        deletePanel.SetActive(false);
        Refresh();
    }

    private void CancelDelete()
    {
        deletePanel.SetActive(false);
    }
}
