using UnityEngine;

// Tienda de herramientas y mejoras (Andrés).
public class Shop : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private MoneyManager moneyManager;
    [SerializeField] private Inventory inventory;

    public void Configure(MoneyManager manager, Inventory playerInventory)
    {
        moneyManager = manager;
        inventory = playerInventory;
    }

    // Comprar herramienta
    public bool BuyTool(ItemData item)
    {
        if (item == null || moneyManager == null || inventory == null)
            return false;

        if (item.type != ItemData.ItemType.Tool)
        {
            Debug.Log("[Shop] Este objeto no es una herramienta.");
            return false;
        }

        if (inventory.HasTool(item))
        {
            Debug.Log("[Shop] Ya tienes esta herramienta.");
            return false;
        }

        if (!moneyManager.CanAfford(item.price))
        {
            Debug.Log("[Shop] No tienes suficiente dinero.");
            return false;
        }

        if (!inventory.pickObject(item))
            return false;

        if (!moneyManager.TrySpendMoney(item.price))
        {
            Debug.LogError("[Shop] No se pudo completar el pago.");
            return false;
        }

        Debug.Log("[Shop] Has comprado: " + item.nameId);
        return true;
    }
}
