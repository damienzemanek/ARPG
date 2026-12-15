using System;
using TMPro;
using UnityEngine;

public class DisplayCurrency : MonoBehaviour
{
    public TextMeshProUGUI txt_goldNum;
    public TextMeshProUGUI txt_crystalNum;

    void Start() => RefreshCurrency();

    public void RefreshCurrency()
    {
        SaverService.Instance.GetData<Items_SavedDataSO>(out var items);
        var goldAmount = items.GetItemData(Items_SavedDataSO.ItemType.Currency, "Gold").amount;
        var crystalAmount = items.GetItemData(Items_SavedDataSO.ItemType.Currency, "Crystals").amount;
        UpdateCurrencyUI(goldAmount, crystalAmount);
    }

    void UpdateCurrencyUI(int gold, int crystals)
    {   
        txt_goldNum.text = gold.ToString();
        txt_crystalNum.text = crystals.ToString();
    }
}
