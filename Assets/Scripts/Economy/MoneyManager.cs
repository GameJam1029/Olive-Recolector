using System;
using UnityEngine;

// Gestor de dinero del jugador (Andrés).
public class MoneyManager : MonoBehaviour
{
    [SerializeField] private int startingMoney = 0;

    private int money;

    public event Action<int> onMoneyChanged;

    public int Money => money;

    private void Awake()
    {
        money = startingMoney;
    }

    public void AddMoney(int amount)
    {
        if (amount <= 0) return;

        money += amount;
        onMoneyChanged?.Invoke(money);
    }

    public bool TrySpendMoney(int amount)
    {
        if (amount <= 0) return false;

        if (money < amount)
        {
            Debug.Log("[MoneyManager] No tienes suficiente dinero.");
            return false;
        }

        money -= amount;
        onMoneyChanged?.Invoke(money);
        return true;
    }

    public bool CanAfford(int amount) => amount > 0 && money >= amount;

    public void SetMoney(int amount)
    {
        money = Mathf.Max(0, amount);
        onMoneyChanged?.Invoke(money);
    }
}
