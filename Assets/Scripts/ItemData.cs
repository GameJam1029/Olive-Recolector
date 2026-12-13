using UnityEngine;

[CreateAssetMenu(fileName = "NuevoItem", menuName = "Inventario/Item Data")]
public class ItemData : ScriptableObject
{
    public string nameId;
    public int size;

    public enum ItemType { Tool, Object }
    public ItemType type;

    [Header("Economía")]
    public int price;

    [Header("Recolección")]
    public int olivesPerHarvest = 1;

    public GameObject prefab; // Campo para asignar el objeto (Prefab)
}
