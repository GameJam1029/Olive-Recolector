using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tarjeta individual de herramienta en la UI de tienda (Andrés).
public class ShopItemUI : MonoBehaviour
{
    [Header("Textos")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private TMP_Text harvestText;
    [SerializeField] private TMP_Text buttonText;

    [Header("Botón")]
    [SerializeField] private Button buyButton;

    public void Setup(ItemData item, bool owned, bool canAfford, Action onBuy)
    {
        nameText.text = item.nameId;
        priceText.text = item.price.ToString("N0") + " €";
        harvestText.text = item.olivesPerHarvest + " aceitunas por interacción";

        buyButton.onClick.RemoveAllListeners();

        if (owned)
        {
            buttonText.text = "Comprada";
            buyButton.interactable = false;
        }
        else if (!canAfford)
        {
            buttonText.text = "Dinero insuficiente";
            buyButton.interactable = false;
        }
        else
        {
            buttonText.text = "Comprar";
            buyButton.interactable = true;
            buyButton.onClick.AddListener(() => onBuy?.Invoke());
        }
    }
}
