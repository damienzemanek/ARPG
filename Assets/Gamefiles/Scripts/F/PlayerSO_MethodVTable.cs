using System;
using System.Collections.Generic;
using System.Linq;
using EMILtools.Extensions;
using Sirenix.OdinInspector;
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerSO Method VTable", menuName = "ARPG/SO/MethodVTables/PlayerSO")]
public class PlayerSO_MethodVTable : SO_MethodVTable
{
    [Required, SerializeField] DataSO_MethodVTable dataSOMethodVTable;
    
    public void DisableEnableRotComposer(GameObject playerGO)
    {
        if (playerGO.Has(out PlayerInstance P)) P.DisableEnableRotComposer();
    }

    public void ToggleFog(GameObject playerGO, bool enable, float density)
    {
        if (playerGO.Has(out PlayerInstance P)) P.ToggleFog(enable, density);
    }

    public void ToggleRain(GameObject playerGO, bool enable)
    {
        if (playerGO.Has(out PlayerInstance P)) P.ToggleRain(enable);
    }

    public void CallPlayerEvent(GameObject playerGO, PlayerEvents.PlayerEvent playerEvent)
    {
        if (playerGO.Has(out PlayerInstance P)) P.CallPlayerEvent(playerEvent);
    }


    public void UnlockNotUnlockedEquipment()
    {
        SaverService.Instance.GetData<Items_SavedDataSO>(out var items);
        List<string> unlockedEquipment = items.equipmentData.ConvertAll(eq => eq.itemName);
        List<string> notUnlockedEquipment = new();
        foreach (var eq in PersistentConfigurationDataHolder.Instance.equipmentsData.equipments)
        {
            if(unlockedEquipment.Contains(eq.Key)) continue;
            notUnlockedEquipment.Add(eq.Key);
        }
        if (notUnlockedEquipment.Count == 0) return;
        string rand = notUnlockedEquipment.Rand();
        UnlockEquipment(PersistentConfigurationDataHolder.Instance.equipmentsData.equipments[rand]);
    }

    public void UnlockNotUnlockedCharacter()
    {
        SaverService.Instance.GetData<CharactersData_SavedDataSO>(out var chars);
        List<string> unlockedCharacters = chars.charactersData.
            Where(cd => cd.hasCharacter).
            Select(cd => cd.characterConfigName)
            .ToList();
        List<string> notUnlockedCharacters = new();
        foreach (var c in PersistentConfigurationDataHolder.Instance.characterConfigs.characterConfigs)
        {
            if(unlockedCharacters.Contains(c.Key)) continue;
            notUnlockedCharacters.Add(c.Key);
        }

        if (notUnlockedCharacters.Count == 0)
        {
            UnlockNotUnlockedEquipment();
            return;
        }
        string rand = notUnlockedCharacters.Rand();
        UnlockCharacter(PersistentConfigurationDataHolder.Instance.characterConfigs.characterConfigs[rand]);
    }
    
    public void UnlockEquipment(EquipmentConfig equipment)
    {
        PlayerInstance.Instance.playerEvents.UnlockEquipment(equipment);
        var reward = new RewardConfigData();
        reward.item = equipment;
        reward.amount = 1;
        dataSOMethodVTable.GiveItem(reward);
    }
    
    public void UnlockCharacter(CharacterConfig character)
    {
        PlayerInstance.Instance.playerEvents.UnlockCharacter(character);
        dataSOMethodVTable.UnlockCharacter(character);
    }
}