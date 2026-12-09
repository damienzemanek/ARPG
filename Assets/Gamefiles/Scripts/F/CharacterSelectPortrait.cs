using System;
using System.Diagnostics;
using System.Linq;
using Sirenix.OdinInspector;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

public class CharacterSelectPortrait : MonoBehaviour
{
    public enum PortraitType
    {
        None,
        InfoDisplay,
        TeamGrid,
    }
    
    public enum CharacterSelectPortraitState
    {
        None,
        Locked,
        Unselected,
        Selected,
        Equipped,
        Empty
    }

    public bool useUnlockData = true;
    public CharacterSelectPortraitState state;
    [FormerlySerializedAs("character")] public CharacterConfig characterCfg;
    [FormerlySerializedAs("image")] [Required] public Image iconImg;
    public Image bgImg;
    public GameObject go_selectedBorder;

    
    public PortraitType portraitType;
    public CharacterInfoDisplay infoDisplay;
    public TeamGrid teamGrid;
    [Required] public GameObject equippedOverlay;
    [Required] public GameObject lockedOverlay;
    [Required] public Sprite spr_unknownCharacter;
    [Required] public Sprite spr_defaultBg;
    [Required] public Sprite spr_selectedBg;
    
    void OnEnable()
    {
        InfoDisplayRegisterPortraits();
        if (characterCfg == null) UpdateState(CharacterSelectPortraitState.Empty);
        else UpdateState();
        
        if(portraitType == PortraitType.TeamGrid && teamGrid == null)
            Debug.LogError("TeamGrid is null on CharacterSelectPortrait " + gameObject.name);
    }

    void OnDisable()
    {
        InfoDisplayUnRegisterPortraits();
    }
    
    
    

    public void InfoDisplayRegisterPortraits()
    {
        if(portraitType == PortraitType.InfoDisplay) infoDisplay.characterSelectPortraits.Add(this);
    }
    
    public void InfoDisplayUnRegisterPortraits()
    {
        if(portraitType == PortraitType.InfoDisplay) infoDisplay.characterSelectPortraits.Remove(this);
    }

    public void UpdateState(CharacterSelectPortraitState optionalToState = CharacterSelectPortraitState.None,
        bool setDirectly = false)
    {
        if (optionalToState != CharacterSelectPortraitState.None) state = optionalToState;
        if (useUnlockData && !setDirectly) // is this is false, the portrait states are manual via inspector
        {
            SaverService.Instance.GetSaverAndData<CharactersData_SavedDataSO>(out _, out var data);
            if(data == null) Debug.LogError("No Character Save Data found");
            if (characterCfg == null)
            {
                SwitchState();
                return;
            }
            var charData = data.GetCharacterData(characterCfg);
            
            // this auto handles InfoDisplayPortraitType
            state = charData.hasCharacter 
                ? CharacterSelectPortraitState.Unselected 
                : CharacterSelectPortraitState.Locked;
            
            if (portraitType == PortraitType.TeamGrid)
            {
                Debug.Log($"{gameObject.name}: Is Team Grid");
                var equipped = data.charactersData.Find(c => c.characterConfigName == characterCfg.occupantName);
                if (equipped != null)
                {
                    Debug.Log($"{gameObject.name}: Found a match: {equipped.characterConfigName}");
                    if (equipped.equipped)
                    {
                        Debug.Log($"{gameObject.name}: Is equipped");
                        state = CharacterSelectPortraitState.Equipped;
                    }
                }
            }
        }
        
        SwitchState();
    }

    Color clear = new Color(0,  0, 0, 0); 
    Color reg = Color.white;
    
    void SwitchState()
    {
        if (characterCfg == null) state = CharacterSelectPortraitState.Empty;
        else iconImg.sprite = characterCfg.portraitArt;
        
        switch (state)
        {
            case CharacterSelectPortraitState.Locked:
                bgImg.sprite = spr_defaultBg;
                go_selectedBorder.SetActive(false);
                lockedOverlay.SetActive(true);
                equippedOverlay.SetActive(false);
                break;
            case CharacterSelectPortraitState.Unselected:
                bgImg.sprite = spr_defaultBg;
                lockedOverlay.SetActive(false);
                equippedOverlay.SetActive(false);
                go_selectedBorder.SetActive(false);
                break;
            case CharacterSelectPortraitState.Selected:
                bgImg.sprite = spr_selectedBg;
                iconImg.color = reg;
                go_selectedBorder.SetActive(true);
                break;
            case CharacterSelectPortraitState.Equipped:
                bgImg.sprite = spr_defaultBg;
                lockedOverlay.SetActive(false);
                equippedOverlay.SetActive(true);
                go_selectedBorder.SetActive(false);
                break;
            case CharacterSelectPortraitState.Empty:
                iconImg.sprite = spr_unknownCharacter;
                bgImg.sprite = spr_defaultBg;
                lockedOverlay.SetActive(false);
                equippedOverlay.SetActive(false);
                go_selectedBorder.SetActive(false);
                break;
        }
        Debug.Log("Char Portrait: State is now: " + state);
    }
    

    public void SelectNewCharacter()
    {
        Debug.Log("CharacterSelectPortrait " + name + " selected");
        infoDisplay.PreviewCharacter(characterCfg);
        UpdateState(CharacterSelectPortraitState.Selected, true);
    }

    public void TeamUX_ClickOnCharacter()
    {
        teamGrid?.ResetState();

        if(characterCfg == null) return;

        if (portraitType == PortraitType.TeamGrid)
        {
            if (state == CharacterSelectPortraitState.Locked) return;
            if (teamGrid.currentlyEquippingPortrait == this) return;
            var alreadyEquippedLoc = teamGrid.allSquares.FirstOrDefault(s => s.currentlyEquippedPortrait == this);
            if (alreadyEquippedLoc != null)
            {
                teamGrid.StartMovingOrDequipping(alreadyEquippedLoc);
                return;
            }
            teamGrid.InteractWithCharacterSelectPortrait(this);
            UpdateState(CharacterSelectPortraitState.Selected, true);
        }
        else if(portraitType == PortraitType.InfoDisplay)
        {
            if(characterCfg == null) return;
            if(state == CharacterSelectPortraitState.Locked) return;
            SelectNewCharacter();
        }
    }

    public void TeamUX_Hover()
    {
        if (characterCfg == null) return;
        if (!useUnlockData) return;
        if (state == CharacterSelectPortraitState.Locked) return;
        iconImg.color = Color.white;
    }
    
    public void TeamUX_Unhover()
    {
        if (characterCfg == null) return;
        if (!useUnlockData) return;
        if (state == CharacterSelectPortraitState.Selected) return;
        iconImg.color = Color.grey;
    }
}
