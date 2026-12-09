using System;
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