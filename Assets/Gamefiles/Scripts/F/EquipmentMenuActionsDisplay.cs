using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EquipmentMenuActionsDisplay : MonoBehaviour
{
    public EquipmentMenuBtn currentlySelectedBtn = null;
    
    public GameObject go_equipDequipBtn;
    public Button btn_equipDequip;
    public TextMeshProUGUI text_buttonLabelEquipDequip;
    
    
    public List<EquipmentDisplaySlot> equippedDisplaySlots = new();
    public List<EquipmentMenuBtn> equipmentInventorySlots = new();


    public GameObject go_infoDisplay;
    public TextMeshProUGUI txt_currentlySelectedEquipment;
    public TextMeshProUGUI txt_currentlySelectedEquipmentDesc;

    [Button]
    public void GrabAllInvEquipmentSlots(Transform parent)
    {
        equipmentInventorySlots.Clear();
        equipmentInventorySlots.AddRange(parent.GetComponentsInChildren<EquipmentMenuBtn>());
    }

    void OnEnable()
    {
        Refresh();
    }

    List<string> alreadyEquippedBuffer = new();
    public void PullInEquippedData()
    {
        SaverService.Instance.GetSaverAndData<CharactersData_SavedDataSO>(out var saver, out var charData);
        var currSelectedCharData = charData.GetCharacterData(CharacterInfoDisplay.Instance.selectedCharacter);
        Debug.Log("Pulling in equipped data for " + currSelectedCharData.characterConfigName);
        currSelectedCharData.equippedEquipment ??= new List<string>();
        
        equippedDisplaySlots.ForEach(s =>
        {
            s.Default();
            s.UnequipFromSlot();
            s.Default();
        });
        equipmentInventorySlots.ForEach(s =>
        {
            s.Dequip();
            s.Default();
        });
        
        alreadyEquippedBuffer.Clear();
        alreadyEquippedBuffer.AddRange(charData.alreadyEquippedEquipment);
        
        foreach (var equippedEquipment in currSelectedCharData.equippedEquipment) // max 2
        {
            var equipBtn = equipmentInventorySlots.FirstOrDefault(e => e.cfg.equipmentEffect.effectName == equippedEquipment);
            
            if (equipBtn == null) { Debug.LogError("Could not find equipped equipment: " + equippedEquipment + " in equipment inventory"); continue; }
            if(equippedDisplaySlots.Any(e => e.currentlyEquippedBtn == equipBtn)) continue;
            
            InternalEquip(equipBtn);
            alreadyEquippedBuffer.Remove(equippedEquipment);
        }

        foreach (var alreadyEquippedEquipment in alreadyEquippedBuffer)
        {
            var invSlot = equipmentInventorySlots.FirstOrDefault(e => e.cfg.equipmentEffect.effectName == alreadyEquippedEquipment);
            if (invSlot == null) { Debug.LogError("Could not find already equipped equipment: " + alreadyEquippedEquipment + " in equipment inventory"); continue; }
            invSlot.Equip();
        }
        
        equippedDisplaySlots.ForEach(s =>
        {
            s.Default();
        });
    }

    public void Refresh()
    {
        go_equipDequipBtn.SetActive(false);
        go_infoDisplay.SetActive(false);
        currentlySelectedBtn = null;
        equippedDisplaySlots.ForEach(s => s.Default());
    }
    

    public void SelectEquipment(EquipmentMenuBtn btn, string alreadyEquippedBy = "")
    {
        if (currentlySelectedBtn != null)
        {
            currentlySelectedBtn.txt_name.color = currentlySelectedBtn.darkened;
            currentlySelectedBtn.img.color = currentlySelectedBtn.darkened;
            currentlySelectedBtn.ForceDefault();
        }
        currentlySelectedBtn = btn;
        go_equipDequipBtn.gameObject.SetActive(true);
        go_infoDisplay.SetActive(true);
        equippedDisplaySlots.ForEach(s => { s.Default(); });
        equipmentInventorySlots.ForEach(s => { s.Default(); });
        btn_equipDequip.interactable = true;
        if (currentlySelectedBtn.state == BtnMenuUIState.Equipped)
        {
            // not already equpped
            if (alreadyEquippedBy == "" || alreadyEquippedBy == CharacterInfoDisplay.Instance.selectedCharacter.occupantName)
            {
                text_buttonLabelEquipDequip.text = "De-equip";
                equippedDisplaySlots
                    .Find(e => e.currentlyEquippedBtn == currentlySelectedBtn)
                    .SelectSlot();
            }
            else
            {
                text_buttonLabelEquipDequip.text = "De-equip (Equipped by " + alreadyEquippedBy + ")";
            }
            
        }
        else if (currentlySelectedBtn.state == BtnMenuUIState.Default)
        {
            text_buttonLabelEquipDequip.text = "Equip";
            if(equippedDisplaySlots.All(s => s.isEquipped))
            {
                text_buttonLabelEquipDequip.text = "Cannot Equip: Max 2 Equipment";
                btn_equipDequip.interactable = false;
            }
        }

        ShowEquipmentInfo(currentlySelectedBtn);
    }

    void InternalEquip(EquipmentMenuBtn btn)
    {
        Debug.Log("Equipping : " + btn.cfg.name + "");
        var slot = equippedDisplaySlots.First(e => !e.isEquipped);
        slot.EquipOnSlot(btn);
        slot.SelectSlot();
        btn.Equip(); 
        btn.AlreadyEquippedByOtherCharacter(CharacterInfoDisplay.Instance.selectedCharacter.occupantName);
        text_buttonLabelEquipDequip.text = "De-equip";
    }
    
    public void PressedEquipDequip()
    {
        Debug.Log("Pressed Equip Dequip");
        if (currentlySelectedBtn.state != BtnMenuUIState.Equipped)
        {
            if(equippedDisplaySlots.All(s => s.isEquipped)) return;
            
            InternalEquip(currentlySelectedBtn);
            SaverService.Instance.GetSaverAndData<CharactersData_SavedDataSO>(out var saver, out var charData);
            var currSelectedCharData = charData.GetCharacterData(CharacterInfoDisplay.Instance.selectedCharacter);
            currSelectedCharData.equippedEquipment ??= new List<string>();
            currSelectedCharData.equippedEquipment.Add(currentlySelectedBtn.cfg.equipmentEffect.effectName);
            charData.alreadyEquippedEquipment.Add(currentlySelectedBtn.cfg.equipmentEffect.effectName);
            saver.Save();
        }
        else
        {
            if (currentlySelectedBtn.alreadyEquippedByChar == "")
            {
                Debug.Log("De-equipping : " + currentlySelectedBtn.cfg.name + "");
                currentlySelectedBtn.Dequip();
                equippedDisplaySlots.Find(e => e.currentlyEquippedBtn == currentlySelectedBtn)
                    .UnequipFromSlot()
                    .Default();
                SaverService.Instance.GetSaverAndData<CharactersData_SavedDataSO>(out var saver, out var charData);
                var currSelectedCharData = charData.GetCharacterData(CharacterInfoDisplay.Instance.selectedCharacter);
                currSelectedCharData.equippedEquipment.Remove(currentlySelectedBtn.cfg.equipmentEffect.effectName);
                charData.alreadyEquippedEquipment.Remove(currentlySelectedBtn.cfg.equipmentEffect.effectName);
                saver.Save();
                text_buttonLabelEquipDequip.text = "Equip";
            }
            else
            {
                Debug.Log("Cross De-equipping : " + currentlySelectedBtn.cfg.name + "");
                currentlySelectedBtn.Dequip();
                SaverService.Instance.GetSaverAndData<CharactersData_SavedDataSO>(out var saver, out var charData);
                var currSelectedCharData = charData.GetCharacterData(currentlySelectedBtn.alreadyEquippedByChar);
                currSelectedCharData.equippedEquipment.Remove(currentlySelectedBtn.cfg.equipmentEffect.effectName);
                charData.alreadyEquippedEquipment.Remove(currentlySelectedBtn.cfg.equipmentEffect.effectName);
                saver.Save();
                text_buttonLabelEquipDequip.text = "Equip";
            }
        }
    }

    public void ShowEquipmentInfo(EquipmentMenuBtn equipBtn)
    {
        go_infoDisplay.SetActive(true);
        txt_currentlySelectedEquipment.text = equipBtn.cfg.name;
        txt_currentlySelectedEquipmentDesc.text = equipBtn.cfg.description;
    }
}