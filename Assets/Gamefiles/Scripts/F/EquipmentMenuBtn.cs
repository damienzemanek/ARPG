

using System;
using System.Linq;
using TMPro;
using UnityEngine;

public class EquipmentMenuBtn : MenuUISlot<EquipmentMenuActionsDisplay, EquipmentConfig>
{
    public string alreadyEquippedByChar = "";
    public TextMeshProUGUI txt_name;
    public bool hasUnlockedEquipment;
    
    protected override void InjectAndSetupImplementation(EquipmentConfig equipCfg)
    {
        img.sprite = equipCfg.icon;
    }

    void OnEnable()
    {
        Default();
        if (cfg != null)
        {
            txt_name.text = cfg.equipmentEffect.effectName;
            img.sprite = cfg.icon;
        }
        else
        {
            txt_name.text = "";
            SetupEmpty();
        }
        
        SaverService.Instance.GetSaverAndData<Items_SavedDataSO>(out var saver, out var itemData);
        hasUnlockedEquipment = itemData.equipmentData.Any(equipment => equipment.itemName == cfg.equipmentEffect.effectName);
    }

    public override void Default()
    {
        if (dependancy.currentlySelectedBtn == this) return;
        ForceDefault();
        img.color = darkened;
        txt_name.color = darkened;
    }

    public override void Hover()
    {
        if (state == BtnMenuUIState.Locked) return;
        img.color = defaultColor;
        txt_name.color = defaultColor;
    }

    public override void Select()
    {
        if (dependancy.currentlySelectedBtn == this) return;
        if (state == BtnMenuUIState.Locked) return;
        bgImg.sprite = selectSprite;
        img.color = defaultColor;
        txt_name.color = defaultColor;
        dependancy.SelectEquipment(this, alreadyEquippedByChar);
    }

    public void AlreadyEquippedByOtherCharacter(string charName)
    {
        Equip();
        Default();
        alreadyEquippedByChar = charName;
    }
    
}