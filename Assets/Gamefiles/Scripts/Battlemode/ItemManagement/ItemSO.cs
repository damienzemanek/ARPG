using System;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;

[Serializable]
[InlineEditor]
[CreateAssetMenu(fileName = "ItemSO", menuName = "ARPG/SO/ItemSO")]
public class ItemSO : ScriptableObject
{ 
    public Items_SavedDataSO.ItemData itemData;
    public Items_SavedDataSO.ItemType itemType;
    [BoxGroup("Settings")] public string description;
    [BoxGroup("Settings")] public Sprite icon;
    [BoxGroup("Settings")] public Sprite squareIcon;

    
    public virtual ItemSO Clone()
    {
        var clone = CreateInstance<ItemSO>();
        clone.itemData = new Items_SavedDataSO.ItemData();
        clone.itemData.itemName = itemData.itemName;
        clone.itemData.amount = itemData.amount;
        clone.itemType = itemType;
        
        clone.icon = icon;
        clone.squareIcon = squareIcon;
        clone.description = description;
        
        return clone;    
    }
    
    public ItemSO ProvideItem(int amount = -1)
    {
        var clone = Clone();
        if(amount > 0) clone.itemData.amount = amount;
        return clone;
    }
}


[Serializable]
[Preserve]
public class RewardConfigData
{
    public int amount = 1;
    public ItemSO item;
}