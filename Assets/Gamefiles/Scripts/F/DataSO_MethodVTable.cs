using System.Collections.Generic;
using System.Linq;
using EMILtools.Extensions;
using UnityEngine;

[CreateAssetMenu(fileName = "DataSO Method VTable", menuName = "ARPG/SO/MethodVTables/DataSO")]
public class DataSO_MethodVTable : SO_MethodVTable
{
    public void UnlockCharacter(CharacterConfig characterCfg)
    {
        SaverService.Instance.GetSaverAndData<CharactersData_SavedDataSO>(out var charSaver, out var data);
        if(data == null) { Debug.LogError("No data found"); return; }
        var charData = data.charactersData.Find(c => c.characterConfigName == characterCfg.occupantName);
        if (charData == null) { Debug.LogError("No character data found, search name was: " + characterCfg.occupantName + ""); return; }
        if (charData.hasCharacter) return;
        
        charData.hasCharacter = true;
        charData.row = -1;
        charData.col = -1;
        charData.level = 1;
        charSaver.Save();
        // no auto equip
        
        
        SaverService.Instance.GetSaverAndData<Items_SavedDataSO>(out var itemSaver, out var itemData);
        foreach (var startingKitAction in characterCfg.startingKitActions)
        {
            itemData.AddItemData(startingKitAction.actionName, Items_SavedDataSO.ItemType.CharacterAction, 1);
            charData.equippedActions.Add(startingKitAction.actionName);
        }
        
        charSaver.Save();
        itemSaver.Save();
        
        foreach (var newStartingKitAction in characterCfg.startingKitActions) {
            Debug.Log("Added starting kit action: " + newStartingKitAction.actionName + " to character: " 
            + characterCfg.occupantName + " amount is " + itemData.GetItemData(Items_SavedDataSO.ItemType.CharacterAction, newStartingKitAction.actionName).amount); }
    }

    public void GiveItems(List<RewardConfigData> rewards)
    {
        SaverService.Instance.GetSaverAndData<Items_SavedDataSO>(out var saver, out var data);
        foreach (var r in rewards)
            data.AddItemData(r.item.itemData.itemName, r.item.itemType, r.amount);
        saver.Save();
    }

    public void GiveItem(RewardConfigData reward)
    {
        SaverService.Instance.GetSaverAndData<Items_SavedDataSO>(out var saver, out var data);
        data.AddItemData(reward.item.itemData.itemName, reward.item.itemType, reward.amount);
        saver.Save();
    }
}