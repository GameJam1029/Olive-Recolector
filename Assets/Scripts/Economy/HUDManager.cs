using TMPro;
using UnityEngine;

// HUD en Canvas con dinero, aceitunas y aceite (Andrés).
public class HUDManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private MoneyManager moneyManager;
    [SerializeField] private Inventory inventory;

    [Header("Textos")]
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private TMP_Text olivesText;
    [SerializeField] private TMP_Text oilText;

    private void OnEnable()
    {
        if (moneyManager != null) moneyManager.onMoneyChanged += UpdateMoney;
        if (inventory != null) inventory.onInventoryChanged += UpdateResources;
    }

    private void Start()
    {
        UpdateAll();
    }

    private void OnDisable()
    {
        if (moneyManager != null) moneyManager.onMoneyChanged -= UpdateMoney;
        if (inventory != null) inventory.onInventoryChanged -= UpdateResources;
    }

    public void UpdateAll()
    {
        if (moneyManager != null) UpdateMoney(moneyManager.Money);
        UpdateResources();
    }

    private void UpdateMoney(int amount)
    {
        if (moneyText != null)
            moneyText.text = amount.ToString("N0") + " €";
    }

    private void UpdateResources()
    {
        if (inventory == null) return;

        int olives = inventory.GetQuantity("aceituna");
        int oil = inventory.GetQuantity("botella_aceite");

        if (olivesText != null) olivesText.text = olives.ToString();
        if (oilText != null) oilText.text = oil.ToString();
    }
}
