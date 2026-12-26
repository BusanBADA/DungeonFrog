
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CauldronCookingUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject cookingPanel;
    [SerializeField] private TMP_Dropdown mainIngredientDropdown;
    [SerializeField] private TMP_Dropdown subIngredientDropdown;
    [SerializeField] private Button cookButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private TMP_Text statusText;

    private Cauldron currentCauldron;
    private PlayerInventory currentInventory;

    private readonly List<ItemType> mainOptions =
        new List<ItemType>();

    private readonly List<ItemType> subOptions =
        new List<ItemType>();

    public bool IsOpen =>
        cookingPanel != null && cookingPanel.activeSelf;

    private void Awake()
    {
        if (cookingPanel != null)
            cookingPanel.SetActive(false);

        if (cookButton != null)
            cookButton.onClick.AddListener(Cook);

        if (closeButton != null)
            closeButton.onClick.AddListener(Close);
    }

    public void Open(
        Cauldron cauldron,
        PlayerInventory inventory)
    {
        if (cauldron == null || inventory == null)
            return;

        currentCauldron = cauldron;
        currentInventory = inventory;

        RefreshOptions();

        cookingPanel.SetActive(true);

        if (statusText != null)
            statusText.text = "주재료와 부재료를 선택하세요.";

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Close()
    {
        if (cookingPanel != null)
            cookingPanel.SetActive(false);

        currentCauldron = null;
        currentInventory = null;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void RefreshOptions()
    {
        if (currentInventory == null)
            return;

        mainOptions.Clear();
        subOptions.Clear();

        mainIngredientDropdown.ClearOptions();
        subIngredientDropdown.ClearOptions();

        List<string> mainLabels = new List<string>();
        List<string> subLabels = new List<string>();

        foreach (InventoryItem item in currentInventory.Items)
        {
            if (CookingRecipeDatabase.IsMainIngredient(item.itemType))
            {
                mainOptions.Add(item.itemType);

                mainLabels.Add(
                    $"{item.itemType} (보유: {item.amount})"
                );
            }

            if (CookingRecipeDatabase.IsSubIngredient(item.itemType))
            {
                subOptions.Add(item.itemType);

                subLabels.Add(
                    $"{item.itemType} (보유: {item.amount})"
                );
            }
        }

        mainIngredientDropdown.AddOptions(mainLabels);
        subIngredientDropdown.AddOptions(subLabels);

        mainIngredientDropdown.interactable =
            mainOptions.Count > 0;

        subIngredientDropdown.interactable =
            subOptions.Count > 0;

        cookButton.interactable =
            mainOptions.Count > 0 &&
            subOptions.Count > 0;

        if (mainOptions.Count == 0)
        {
            mainIngredientDropdown.captionText.text =
                "주재료 없음";
        }

        if (subOptions.Count == 0)
        {
            subIngredientDropdown.captionText.text =
                "부재료 없음";
        }
    }

    private void Cook()
    {
        if (currentCauldron == null ||
            currentInventory == null)
            return;

        if (mainOptions.Count == 0 || subOptions.Count == 0)
        {
            SetStatus("요리에 필요한 재료가 없습니다.");
            return;
        }

        int mainIndex = mainIngredientDropdown.value;
        int subIndex = subIngredientDropdown.value;

        if (mainIndex < 0 || mainIndex >= mainOptions.Count ||
            subIndex < 0 || subIndex >= subOptions.Count)
        {
            SetStatus("재료를 선택해주세요.");
            return;
        }

        ItemType mainIngredient = mainOptions[mainIndex];
        ItemType subIngredient = subOptions[subIndex];

        bool success = currentCauldron.TryCook(
            currentInventory,
            mainIngredient,
            subIngredient
        );

        if (success)
        {
            SetStatus("요리가 완성되었습니다!");

            RefreshOptions();
        }
        else
        {
            SetStatus("요리에 실패했습니다. 재료와 설정을 확인하세요.");
        }
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }
}
