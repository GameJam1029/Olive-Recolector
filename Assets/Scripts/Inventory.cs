using System;
using System.Collections.Generic;
using UnityEngine;

// =====================================================================
//  Inventory.cs — Inventario unificado (Fernando + Andrés + Ricardo)
// ---------------------------------------------------------------------
//  Combina en un único script limpio:
//    - Fernando : pickObject, hotbar (currentTool, OnChangeToolUp/Down),
//                 transportWithHands.
//    - Andrés   : onInventoryChanged, AddObjectAmount, GetQuantity,
//                 HasTool, RemoveObject (bool), GetOlivesPerHarvest, GetTools.
//    - Ricardo  : GetCount (alias de GetQuantity) y RemoveUpTo (devuelve int).
// =====================================================================

public class Inventory : MonoBehaviour
{
    public int maxCapacity = 30;
    public event Action transportWithHands;
    public event Action onInventoryChanged;

    public ItemData currentTool;
    private int iTool;

    private readonly Dictionary<string, int> objects = new Dictionary<string, int>();
    private readonly Dictionary<string, int> itemSizes = new Dictionary<string, int>();
    private readonly List<ItemData> tools = new List<ItemData>();

    // ───────────── AÑADIR OBJETOS / HERRAMIENTAS ─────────────

    public bool pickObject(ItemData item)
    {
        if (item == null) return false;

        if (item.type == ItemData.ItemType.Object)
        {
            int itemSize = Mathf.Max(1, item.size);
            int usedCapacity = GetUsedCapacity();

            if (usedCapacity + itemSize <= maxCapacity)
            {
                itemSizes[item.nameId] = itemSize;
                objects.TryGetValue(item.nameId, out int current);
                objects[item.nameId] = current + 1;

                onInventoryChanged?.Invoke();
                return true;
            }

            // Si el objeto solo ya supera la capacidad total, se transporta con las manos (Fernando).
            if (itemSize > maxCapacity)
            {
                signalTransportWithHands();
            }
            else
            {
                Debug.Log("[Inventory] Espacio lleno.");
            }
            return false;
        }

        if (item.type == ItemData.ItemType.Tool)
        {
            if (tools.Contains(item))
            {
                Debug.Log("[Inventory] Ya tienes la herramienta: " + item.nameId);
                return false;
            }

            tools.Add(item);
            if (currentTool == null)
            {
                currentTool = item;
                iTool = tools.Count - 1;
            }

            onInventoryChanged?.Invoke();
            return true;
        }

        return false;
    }

    /// <summary>Añade varias unidades de un objeto si caben todas.</summary>
    public bool AddObjectAmount(ItemData item, int amount)
    {
        if (item == null || item.type != ItemData.ItemType.Object || amount <= 0)
            return false;

        int itemSize = Mathf.Max(1, item.size);
        if (GetUsedCapacity() + amount * itemSize > maxCapacity)
        {
            Debug.Log("[Inventory] Espacio insuficiente.");
            if (itemSize > maxCapacity) signalTransportWithHands();
            return false;
        }

        itemSizes[item.nameId] = itemSize;
        objects.TryGetValue(item.nameId, out int current);
        objects[item.nameId] = current + amount;

        onInventoryChanged?.Invoke();
        return true;
    }

    // ───────────── CONSULTAS (Andrés / Ricardo / HUD) ─────────────

    /// <summary>Devuelve cuántas unidades hay de un recurso por su nameId.</summary>
    public int GetQuantity(string nameId)
    {
        if (string.IsNullOrEmpty(nameId)) return 0;
        return objects.TryGetValue(nameId, out int count) ? count : 0;
    }

    /// <summary>Alias de GetQuantity (usado por los scripts de Ricardo).</summary>
    public int GetCount(string nameId) => GetQuantity(nameId);

    /// <summary>Espacio total ocupado actualmente en la cesta.</summary>
    public int GetUsedCapacity()
    {
        int used = 0;
        foreach (var pair in objects)
        {
            int size = itemSizes.TryGetValue(pair.Key, out int s) ? s : 1;
            used += pair.Value * size;
        }
        return used;
    }

    public bool HasTool(ItemData item) => item != null && tools.Contains(item);

    public IReadOnlyList<ItemData> GetTools() => tools;

    /// <summary>Capacidad de recolección de la mejor herramienta comprada.</summary>
    public int GetOlivesPerHarvest()
    {
        int amount = 1;
        foreach (ItemData tool in tools)
        {
            if (tool.type == ItemData.ItemType.Tool)
                amount = Mathf.Max(amount, tool.olivesPerHarvest);
        }
        return amount;
    }

    // ───────────── ELIMINAR OBJETOS (Andrés / Ricardo) ─────────────

    /// <summary>Elimina exactamente 'amount' unidades. Devuelve true si se pudo (usado por SellZone).</summary>
    public bool RemoveObject(string nameId, int amount)
    {
        if (amount <= 0 || !objects.TryGetValue(nameId, out int current) || current < amount)
            return false;

        int remaining = current - amount;
        if (remaining <= 0) objects.Remove(nameId);
        else objects[nameId] = remaining;

        onInventoryChanged?.Invoke();
        return true;
    }

    /// <summary>Elimina hasta 'maxAmount' unidades y devuelve cuántas se quitaron realmente (usado por OilMill).</summary>
    public int RemoveUpTo(string nameId, int maxAmount)
    {
        if (maxAmount <= 0 || !objects.TryGetValue(nameId, out int current) || current <= 0)
            return 0;

        int removed = Mathf.Min(current, maxAmount);
        int remaining = current - removed;
        if (remaining <= 0) objects.Remove(nameId);
        else objects[nameId] = remaining;

        onInventoryChanged?.Invoke();
        return removed;
    }

    // ───────────── HOTBAR Y TRANSPORTE (Fernando) ─────────────

    public void signalTransportWithHands()
    {
        transportWithHands?.Invoke();
    }

    public void OnChangeToolUp()
    {
        if (tools.Count == 0) return;
        iTool = (iTool - 1 + tools.Count) % tools.Count;
        currentTool = tools[iTool];
    }

    public void OnChangeToolDown()
    {
        if (tools.Count == 0) return;
        iTool = (iTool + 1) % tools.Count;
        currentTool = tools[iTool];
    }
}
