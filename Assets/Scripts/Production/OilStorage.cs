using System;
using UnityEngine;

// Depósito de aceite ya producido, esperando a que el jugador lo recoja (Ricardo).
public class OilStorage : MonoBehaviour
{
    [SerializeField, Min(1)] private int capacity = 20;

    public event Action Changed;

    public int Capacity => capacity;
    public int Amount { get; private set; }
    public bool IsFull => Amount >= capacity;

    public void Add(int amount)
    {
        Amount = Mathf.Min(capacity, Amount + Mathf.Max(0, amount));
        Changed?.Invoke();
    }

    public void Remove(int amount)
    {
        Amount = Mathf.Max(0, Amount - Mathf.Max(0, amount));
        Changed?.Invoke();
    }
}
