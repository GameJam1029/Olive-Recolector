using System;
using UnityEngine;

// Punto de entrada a la almazara: los demás scripts hablan con este (Ricardo).
public class OilMill : MonoBehaviour
{
    [SerializeField] private ProductionManager production;
    [SerializeField] private OilStorage storage;

    [Header("Objetos del inventario")]
    [SerializeField] private ItemData oliveItem;
    [SerializeField] private ItemData oilItem;

    public event Action OnMillStateChanged;

    public ProductionManager Production => production;
    public OilStorage Storage => storage;

    /// <summary>Conecta referencias en ejecución (usado por el integrador de SampleScene).</summary>
    public void Configure(ProductionManager productionManager, OilStorage oilStorage, ItemData olive, ItemData oil)
    {
        if (isActiveAndEnabled) Unsubscribe();
        production = productionManager;
        storage = oilStorage;
        oliveItem = olive;
        oilItem = oil;
        if (isActiveAndEnabled) Subscribe();
    }

    private void OnEnable() => Subscribe();
    private void OnDisable() => Unsubscribe();

    private void Subscribe()
    {
        if (production != null) production.Changed += NotifyChange;
        if (storage != null) storage.Changed += NotifyChange;
    }

    private void Unsubscribe()
    {
        if (production != null) production.Changed -= NotifyChange;
        if (storage != null) storage.Changed -= NotifyChange;
    }

    private void NotifyChange() => OnMillStateChanged?.Invoke();

    public int GetStoredOlives() => production != null ? production.StoredOlives : 0;
    public int GetStoredOil() => storage != null ? storage.Amount : 0;

    public bool CanDepositOlives(int amount)
    {
        return production != null && amount > 0 && production.StoredOlives + amount <= production.OliveCapacity;
    }

    // Deposita hasta "amount" aceitunas y devuelve cuántas han entrado.
    public int DepositOlives(Inventory playerInventory, int amount)
    {
        if (playerInventory == null || production == null || oliveItem == null) return 0;

        int freeSpace = production.OliveCapacity - production.StoredOlives;
        int toDeposit = Mathf.Min(amount, freeSpace);
        if (toDeposit <= 0) return 0;

        int removed = playerInventory.RemoveUpTo(oliveItem.nameId, toDeposit);
        return production.AddOlives(removed);
    }

    // Pasa al jugador el aceite que le quepa y devuelve cuánto ha recogido.
    public int CollectOil(Inventory playerInventory)
    {
        if (playerInventory == null || storage == null || oilItem == null) return 0;

        int collected = 0;

        while (storage.Amount > 0 && playerInventory.pickObject(oilItem))
        {
            storage.Remove(1);
            collected++;
        }

        return collected;
    }

    // Deposita todas las aceitunas que lleve el jugador.
    public int DepositAllOlives(Inventory playerInventory)
    {
        if (playerInventory == null || oliveItem == null) return 0;
        return DepositOlives(playerInventory, playerInventory.GetCount(oliveItem.nameId));
    }
}
