using System;
using UnityEngine;

// =====================================================================
//  OliveTree.cs — Olivo con stock de aceitunas (dueño: NICOLÁS)
// ---------------------------------------------------------------------
//  Es el ÚNICO script que modifica cuántas aceitunas tiene un árbol
//  (regla "un dueño por dato").
//
//  Al recolectar (a mano o con vara), las aceitunas pasan DIRECTAMENTE
//  al Inventory de Fernando mediante pickObject(oliveItem).
// =====================================================================

/// <summary>Olivo interactuable que entrega aceitunas directamente al inventario.</summary>
[DisallowMultipleComponent]
public class OliveTree : MonoBehaviour
{
    // ───────────── CONFIGURACIÓN (Inspector) ─────────────

    [Header("Stock de aceitunas")]
    [Tooltip("Máximo de aceitunas que puede almacenar el árbol (lo lee el HUD).")]
    [SerializeField, Min(1)] private int maxOlives = 30;

    [Tooltip("Si está activo, cada árbol empieza con una cantidad aleatoria entre min y max (y va creciendo con el tiempo).")]
    [SerializeField] private bool randomizeStartingOlives = true;

    [Tooltip("Mínimo inicial si randomizeStartingOlives está activo.")]
    [SerializeField, Min(0)] private int startingOlivesMin = 6;

    [Tooltip("Máximo inicial si randomizeStartingOlives está activo.")]
    [SerializeField, Min(0)] private int startingOlivesMax = 15;

    [Tooltip("Aceitunas iniciales fijas si randomizeStartingOlives está desactivado.")]
    [SerializeField, Min(0)] private int startingOlives = 10;

    [Header("Recolección a mano")]
    [Tooltip("Mínimo de aceitunas que se obtienen al recolectar a mano.")]
    [SerializeField, Min(1)] private int handHarvestMin = 3;
    [Tooltip("Máximo de aceitunas que se obtienen al recolectar a mano.")]
    [SerializeField, Min(1)] private int handHarvestMax = 5;

    [Header("Recolección con vara")]
    [Tooltip("Mínimo de aceitunas que se obtienen por golpe de vara.")]
    [SerializeField, Min(1)] private int stickHarvestMin = 6;
    [Tooltip("Máximo de aceitunas que se obtienen por golpe de vara.")]
    [SerializeField, Min(1)] private int stickHarvestMax = 10;
    [Tooltip("Segundos de espera entre dos golpes de vara al mismo árbol.")]
    [SerializeField, Min(0f)] private float stickCooldown = 1.5f;

    [Header("Visual (opcional)")]
    [Tooltip("Padre de las aceitunas decorativas de la copa. Se muestran según el stock.")]
    [SerializeField] private Transform oliveVisualsRoot;

    // ───────────── EVENTOS ─────────────

    /// <summary>Se lanza cuando cambia el stock: (aceitunas actuales, máximo). Útil para UI.</summary>
    public event Action<int, int> OnOlivesChanged;

    // ───────────── ESTADO INTERNO ─────────────

    private int currentOlives;      // Stock actual del árbol
    private float nextStickHitTime; // Momento (Time.time) a partir del cual se puede volver a golpear

    // ───────────── PROPIEDADES DE SOLO LECTURA ─────────────

    public int MaxOlives => maxOlives;
    public bool IsEmpty => currentOlives <= 0;
    public bool IsFull => currentOlives >= maxOlives;

    // ───────────── CICLO DE VIDA ─────────────

    private void Awake()
    {
        int initial = randomizeStartingOlives
            ? UnityEngine.Random.Range(startingOlivesMin, startingOlivesMax + 1)
            : startingOlives;

        currentOlives = Mathf.Clamp(initial, 0, maxOlives);
        RefreshVisuals();
    }

    private void Start()
    {
        OnOlivesChanged?.Invoke(currentOlives, maxOlives);
    }

    private void OnValidate()
    {
        startingOlives = Mathf.Min(startingOlives, maxOlives);
        startingOlivesMin = Mathf.Min(startingOlivesMin, maxOlives);
        startingOlivesMax = Mathf.Clamp(startingOlivesMax, startingOlivesMin, maxOlives);
        handHarvestMax = Mathf.Max(handHarvestMax, handHarvestMin);
        stickHarvestMax = Mathf.Max(stickHarvestMax, stickHarvestMin);
    }

    // ───────────── API PÚBLICA ─────────────

    /// <summary>Aceitunas que quedan en el árbol.</summary>
    public int GetAvailableOlives()
    {
        return currentOlives;
    }

    /// <summary>Capacidad máxima de aceitunas que puede almacenar el árbol (útil para el HUD).</summary>
    public int GetMaxOlives()
    {
        return maxOlives;
    }

    /// <summary>Recolección manual: entrega entre 3 y 5 aceitunas al inventario de Fernando.</summary>
    public int HarvestByHand(Inventory targetInventory, ItemData oliveItem)
    {
        int requested = UnityEngine.Random.Range(handHarvestMin, handHarvestMax + 1);
        return GiveOlives(targetInventory, oliveItem, requested);
    }

    /// <summary>Golpe con vara: entrega más aceitunas al inventario de Fernando, con cooldown.</summary>
    public int HitWithStick(Inventory targetInventory, ItemData oliveItem)
    {
        if (!IsStickReady())
        {
            return 0;
        }

        int requested = UnityEngine.Random.Range(stickHarvestMin, stickHarvestMax + 1);
        int given = GiveOlives(targetInventory, oliveItem, requested);

        if (given > 0)
        {
            nextStickHitTime = Time.time + stickCooldown;
        }
        return given;
    }

    /// <summary>Recupera aceitunas sin pasar del máximo. Lo llama TreeRegrowth.</summary>
    public void RegrowOlives(int amount)
    {
        if (amount <= 0 || IsFull)
        {
            return;
        }

        currentOlives = Mathf.Min(currentOlives + amount, maxOlives);
        NotifyOlivesChanged();
    }

    /// <summary>¿Ha pasado el cooldown de la vara?</summary>
    public bool IsStickReady()
    {
        return Time.time >= nextStickHitTime;
    }

    /// <summary>Segundos que faltan para poder golpear con la vara (0 si ya se puede).</summary>
    public float GetStickCooldownRemaining()
    {
        return Mathf.Max(0f, nextStickHitTime - Time.time);
    }

    /// <summary>Asigna el contenedor de aceitunas visuales en ejecución y refresca su visibilidad.</summary>
    public void SetOliveVisualsRoot(Transform visualsRoot)
    {
        oliveVisualsRoot = visualsRoot;
        RefreshVisuals();
    }

    // ───────────── LÓGICA INTERNA ─────────────

    /// <summary>
    /// Entrega aceitunas al Inventory de Fernando llamando a pickObject(oliveItem)
    /// una vez por aceituna. Si el inventario se llena, para y solo resta del árbol
    /// las que realmente entraron.
    /// </summary>
    private int GiveOlives(Inventory targetInventory, ItemData oliveItem, int requested)
    {
        if (targetInventory == null || oliveItem == null)
        {
            Debug.LogWarning($"[OliveTree] '{name}': falta Inventory o OliveItemData.");
            return 0;
        }

        int maxToGive = Mathf.Min(requested, currentOlives);
        if (maxToGive <= 0)
        {
            Debug.Log($"[OliveTree] '{name}' no tiene aceitunas.");
            return 0;
        }

        int given = 0;
        for (int i = 0; i < maxToGive; i++)
        {
            if (!targetInventory.pickObject(oliveItem))
            {
                break;
            }
            given++;
        }

        if (given > 0)
        {
            currentOlives -= given;
            NotifyOlivesChanged();
            Debug.Log($"[OliveTree] +{given} aceitunas guardadas en Inventory (quedan {currentOlives}/{maxOlives}).");
        }
        return given;
    }

    private void NotifyOlivesChanged()
    {
        RefreshVisuals();
        OnOlivesChanged?.Invoke(currentOlives, maxOlives);
    }

    /// <summary>Enciende tantas aceitunas decorativas como corresponda al % de stock.</summary>
    private void RefreshVisuals()
    {
        if (oliveVisualsRoot == null || oliveVisualsRoot.childCount == 0)
        {
            return;
        }

        int totalVisuals = oliveVisualsRoot.childCount;
        float fillRatio = (float)currentOlives / maxOlives;
        int visibleCount = Mathf.CeilToInt(fillRatio * totalVisuals);

        for (int i = 0; i < totalVisuals; i++)
        {
            oliveVisualsRoot.GetChild(i).gameObject.SetActive(i < visibleCount);
        }
    }
}
