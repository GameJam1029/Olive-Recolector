using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Panel Canvas de la tienda (Andrés).
public class ShopUI : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Shop shop;
    [SerializeField] private MoneyManager moneyManager;
    [SerializeField] private Inventory inventory;

    [Header("Interfaz")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private Transform content;
    [SerializeField] private GameObject itemPrefab;
    [SerializeField] private TMP_Text moneyText;

    [Header("Herramientas disponibles")]
    [SerializeField] private List<ItemData> availableTools = new List<ItemData>();

    private void OnEnable()
    {
        if (moneyManager != null)
        {
            moneyManager.onMoneyChanged += UpdateMoney;
            UpdateMoney(moneyManager.Money);
        }

        if (inventory != null)
        {
            inventory.onInventoryChanged += RefreshShop;
        }

        RefreshShop();
    }

    private void OnDisable()
    {
        if (moneyManager != null) moneyManager.onMoneyChanged -= UpdateMoney;
        if (inventory != null) inventory.onInventoryChanged -= RefreshShop;
    }

    public void OpenShop()
    {
        if (shopPanel != null) shopPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        RefreshShop();
    }

    public void CloseShop()
    {
        if (shopPanel != null) shopPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void UpdateMoney(int amount)
    {
        if (moneyText != null)
            moneyText.text = amount.ToString("N0") + " €";
    }

    public void RefreshShop()
    {
        if (content == null || itemPrefab == null || inventory == null || moneyManager == null)
            return;

        foreach (Transform child in content)
        {
            Destroy(child.gameObject);
        }

        foreach (ItemData item in availableTools)
        {
            if (item == null || item.type != ItemData.ItemType.Tool)
                continue;

            GameObject newItem = Instantiate(itemPrefab, content);
            ShopItemUI itemUI = newItem.GetComponent<ShopItemUI>();

            if (itemUI == null)
            {
                Debug.LogError("[ShopUI] El prefab necesita el componente ShopItemUI.");
                continue;
            }

            bool owned = inventory.HasTool(item);
            itemUI.Setup(item, owned, moneyManager.CanAfford(item.price), () => BuyTool(item));
        }
    }

    private void BuyTool(ItemData item)
    {
        if (shop != null && shop.BuyTool(item))
        {
            Debug.Log("[ShopUI] Compra realizada: " + item.nameId);
        }

        RefreshShop();
    }
}
