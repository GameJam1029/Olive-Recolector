using UnityEngine;

// Zona de venta automática de botellas de aceite (Andrés).
public class SellZone : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private MoneyManager moneyManager;

    [Header("Configuración")]
    [SerializeField] private int pricePerBottle = 20;

    public int PricePerBottle => pricePerBottle;

    public void Configure(MoneyManager manager, int price = 20)
    {
        moneyManager = manager;
        pricePerBottle = Mathf.Max(1, price);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        Inventory inventory = other.GetComponentInParent<Inventory>();
        if (inventory == null) return;

        SellAllOil(inventory);
    }

    /// <summary>Vende todas las botellas de aceite del inventario. Devuelve el dinero ganado.</summary>
    public int SellAllOil(Inventory inventory)
    {
        if (inventory == null || moneyManager == null) return 0;

        int bottles = inventory.GetQuantity("botella_aceite");
        if (bottles <= 0) return 0;

        int totalProfit = bottles * pricePerBottle;
        if (inventory.RemoveObject("botella_aceite", bottles))
        {
            moneyManager.AddMoney(totalProfit);
            Debug.Log($"[SellZone] Vendidas {bottles} botellas de aceite por {totalProfit} €.");
            return totalProfit;
        }
        return 0;
    }
}
