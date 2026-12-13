using System;
using UnityEngine;

// Guarda las aceitunas depositadas y las convierte en aceite con un temporizador (Ricardo).
public class ProductionManager : MonoBehaviour
{
    [SerializeField] private OilStorage storage;

    [Header("Valores del GDD")]
    [SerializeField, Min(1)] private int olivesPerOil = 5;
    [SerializeField, Min(0.1f)] private float productionTime = 30f;
    [SerializeField, Min(1)] private int oliveCapacity = 100;

    private float timer;

    public event Action Changed;

    public int StoredOlives { get; private set; }
    public int OliveCapacity => oliveCapacity;

    public bool IsProducing => storage != null && StoredOlives >= olivesPerOil && !storage.IsFull;
    public float SecondsLeft => Mathf.Max(0f, productionTime - timer);

    public float GetProductionProgress() => Mathf.Clamp01(timer / productionTime);

    /// <summary>Asigna el depósito en ejecución si no se enlazó en el Inspector.</summary>
    public void Configure(OilStorage oilStorage)
    {
        storage = oilStorage;
    }

    private void Update()
    {
        if (!IsProducing) return;

        timer += Time.deltaTime;

        if (timer >= productionTime)
        {
            timer = 0f;
            StoredOlives -= olivesPerOil;
            storage.Add(1);
            Changed?.Invoke();
        }
    }

    // Devuelve cuántas aceitunas han cabido realmente.
    public int AddOlives(int amount)
    {
        int accepted = Mathf.Clamp(amount, 0, Mathf.Max(0, oliveCapacity - StoredOlives));
        if (accepted == 0) return 0;

        StoredOlives += accepted;
        Changed?.Invoke();
        return accepted;
    }

    // Mejora de velocidad. 2 = el doble de rápido.
    public void UpgradeProductionSpeed(float multiplier)
    {
        if (multiplier <= 0f) return;

        float progress = GetProductionProgress();
        productionTime = Mathf.Max(0.1f, productionTime / multiplier);
        timer = progress * productionTime;
        Changed?.Invoke();
    }

    // Mejora de capacidad. Se indica la nueva capacidad total de aceitunas.
    public void UpgradeMillCapacity(int newCapacity)
    {
        oliveCapacity = Mathf.Max(oliveCapacity, newCapacity);
        Changed?.Invoke();
    }
}
