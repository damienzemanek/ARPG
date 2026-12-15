using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using static CharacterSelectPortrait;
using static CharacterSelectPortraitSquare;

public class TeamGrid : MonoBehaviour
{
    public enum CurrentOperation
    {
        None,
        Equipping,
        MovingOrDequipping,
    }

    [Required] public UiOrchestration UiOrchestration;
    [ReadOnly] public CurrentOperation currentOperation = CurrentOperation.None;
    [ReadOnly] public CharacterSelectPortraitSquare currentlySelectedSquare = null;
    [ReadOnly] public CharacterSelectPortrait currentlyEquippingPortrait = null;

    [Required] public GameObject go_btnRemove;
    [Required] public GameObject go_btnStopMoving;
    [Required] public GameObject go_btnStopEquipping;

    [Required] public GameObject lbl_currentlyEquipping;
    [Required] public GameObject lbl_moving;
    [Required] public GameObject lbl_selectAnOpenTile;
    [Required] public Transform gridParent;
    [Required] public Transform portraitsParent;
    [Required] public List<CharacterSelectPortraitSquare> allSquares = new();
    [Required] public List<CharacterSelectPortrait> allPortraits = new();
    
    public float maxEquippableCharacters = 3;

    public string cannotRemoveFinalCharText = "Cannot remove last character\nYou must have one character equipped at all times";

    [Button]
    public void InitGrid()
    {
        gridParent.GetComponentsInChildren(allSquares);
        portraitsParent.GetComponentsInChildren(allPortraits);
    }
    
    void OnEnable()
    {
        if(allPortraits.Any(p => p == null)) InitGrid();
        allSquares.ForEach(s =>
        {
            s.InitFromTeamGrid();
        });
        
        ResetState();
        OpenTeamGrid();
    }
    
    // public void UnequipFromGrid(CharacterConfig cfg)
    // {
    //     var matchSquare = allSquares.First(s => s.character == cfg);
    //     matchSquare.UpdateSquareState(CharacterSelectPortraitSquareState.None);
    // }

    public void ResetState()
    {
        currentOperation = CurrentOperation.None;
        currentlyEquippingPortrait = null;
        currentlySelectedSquare = null;
        lbl_moving.SetActive(false);
        lbl_currentlyEquipping.SetActive(false);
        lbl_selectAnOpenTile.SetActive(false);
        
        go_btnRemove.gameObject.SetActive(false);
        go_btnStopMoving.gameObject.SetActive(false);
        go_btnStopEquipping.SetActive(false);
        
        foreach (var sq in allSquares)
        {
            if(sq.currentlyEquippedPortrait == null)
                sq.UpdateSquareState(CharacterSelectPortraitSquareState.None);
        }
        
        foreach (var p  in allPortraits)
        {
            if (p.state == CharacterSelectPortraitState.Equipped)
            {
                p.go_selectedBorder.gameObject.SetActive(false);
                continue;
            }
            if (p.state == CharacterSelectPortraitState.Locked) continue;
            p.UpdateState(CharacterSelectPortraitState.Unselected);
            p.go_selectedBorder.gameObject.SetActive(false);
        }
    }
    
    public void OpenTeamGrid()
    {
        SaverService.Instance.GetSaverAndData<CharactersData_SavedDataSO>(out _, out var charData);
        foreach (var sqaure in allSquares)
        {
            var row = sqaure.row;
            var col = sqaure.col;
            Debug.Log("Team Grid Setting Tile: " + row + ", " + col + "");
            var match = charData.charactersData.FirstOrDefault(c => c.row == row && c.col == col);
            if (match == null || !match.hasCharacter) continue;
            Debug.Log("Team Grid Found Match: " + match.characterConfigName + "");
            var potentialCharacter = match.characterConfigName;
            var matchingPortrait = allPortraits.First(p => p.characterCfg.occupantName == potentialCharacter); // has to have a match
            Debug.Log("Team Grid Found Corrosponding Char Portrait: " + matchingPortrait.characterCfg.occupantName + "");
            matchingPortrait.UpdateState(CharacterSelectPortraitState.Equipped);
            sqaure.currentlyEquippedPortrait = matchingPortrait;
            sqaure.UpdateSquareState(CharacterSelectPortraitSquareState.Unselected);
        }
        
        foreach (var p in allPortraits)
            p.TeamUX_Unhover();
    }

    public void InteractWithCharacterSelectPortrait(CharacterSelectPortrait portrait)
    {
        if (currentOperation == CurrentOperation.None) StartEquipping(portrait);
        else if (currentOperation == CurrentOperation.Equipping)
        {
            if (portrait == currentlyEquippingPortrait)
                ResetState();
            else
            {
                currentlyEquippingPortrait.UpdateState(CharacterSelectPortraitState.Unselected);
                currentlyEquippingPortrait.go_selectedBorder.gameObject.SetActive(false);
                currentlyEquippingPortrait.TeamUX_Unhover();
                currentlyEquippingPortrait = portrait;
                currentlyEquippingPortrait.UpdateState(CharacterSelectPortraitState.Equipped);
            }
        }
    }

    public void InteractWithCharacterSelectPortraitSquare(CharacterSelectPortraitSquare square)
    {
        if (currentOperation == CurrentOperation.None) StartMovingOrDequipping(square);
        else if (currentOperation == CurrentOperation.MovingOrDequipping) ResetState();
    }
    
    public void StartEquipping(CharacterSelectPortrait portrait)
    {
        SaverService.Instance.GetData<CharactersData_SavedDataSO>(out var charData);
        var amountOfEquippedCharacters = charData.charactersData.Count(c => c.equipped);
        if (amountOfEquippedCharacters >= maxEquippableCharacters)
        {
            UiOrchestration.Alert("Cannot equip more than " + maxEquippableCharacters + " characters");
            return;
        }
        
        foreach (var p in allPortraits)
        {
            p.UpdateState(CharacterSelectPortraitState.Unselected);
            p.go_selectedBorder.gameObject.SetActive(false);
        }

        
        currentOperation = CurrentOperation.Equipping;
        currentlyEquippingPortrait = portrait;
        lbl_moving.SetActive(false);
        lbl_currentlyEquipping.SetActive(true);
        lbl_selectAnOpenTile.SetActive(true);
        go_btnStopMoving.gameObject.SetActive(false);
        go_btnRemove.SetActive(false);
        go_btnStopEquipping.SetActive(true);


        foreach (var sq in allSquares)
        {
            if(sq.currentlyEquippedPortrait == null)
                sq.UpdateSquareState(CharacterSelectPortraitSquareState.Selectable);
        }
    }
    

    public void StartMovingOrDequipping(CharacterSelectPortraitSquare square)
    {
        currentOperation = CurrentOperation.MovingOrDequipping;
        currentlySelectedSquare = square;
        lbl_moving.SetActive(true);
        lbl_selectAnOpenTile.SetActive(true);
        lbl_currentlyEquipping.SetActive(false);
        go_btnStopMoving.gameObject.SetActive(true);
        go_btnRemove.SetActive(true);     
        go_btnStopEquipping.SetActive(false);
        square.currentlyEquippedPortrait.UpdateState(CharacterSelectPortraitState.Selected);
        square.currentlyEquippedPortrait.go_selectedBorder.gameObject.SetActive(true);
        
        foreach (var sq in allSquares)
        {
            if(sq.currentlyEquippedPortrait == null)
                sq.UpdateSquareState(CharacterSelectPortraitSquareState.Selectable);
        }
    }
    
    public void EquipCharacter(CharacterSelectPortraitSquare square)
    {
        if (allSquares.Any(s => s.currentlyEquippedPortrait == currentlyEquippingPortrait))
        {
            var alreadyEquippedLoc = allSquares.First(s => s.currentlyEquippedPortrait == currentlyEquippingPortrait);
            alreadyEquippedLoc.UpdateSquareState(CharacterSelectPortraitSquareState.None);
        }
        
        Debug.Log("Equipping Character" + currentlyEquippingPortrait.characterCfg.occupantName + " to square " + square.row + ", " + square.col + "");
        currentlyEquippingPortrait.UpdateState(CharacterSelectPortraitState.Equipped, true);
        SaverService.Instance.GetSaverAndData<CharactersData_SavedDataSO>(out var charSaver, out var charData);
        var matchingChar = charData.charactersData.Find(c =>
            c.characterConfigName == currentlyEquippingPortrait.characterCfg.occupantName);
        matchingChar.equipped = true;
        matchingChar.row = square.row;
        matchingChar.col = square.col;
        charSaver.Save();
    }

    private List<CharacterSelectPortrait> characterPortraitsBuffer = new List<CharacterSelectPortrait>();
    public void Btn_Remove()
    {
        characterPortraitsBuffer.Clear();
        characterPortraitsBuffer = allPortraits
            .Where(p => p.state == CharacterSelectPortraitState.Equipped)
            .ToList();
        if (characterPortraitsBuffer.Count <= 1)
        {
            // alert
            UiOrchestration.Alert(cannotRemoveFinalCharText);
            return;
        }
            
        SaverService.Instance.GetSaverAndData<CharactersData_SavedDataSO>(out var charSaver, out var charData);
        var data = charData.charactersData.Find(c =>
            c.characterConfigName == currentlySelectedSquare.currentlyEquippedPortrait.characterCfg.occupantName);
        data.row = -1;
        data.col = -1;
        data.equipped = false;
        charSaver.Save();
        currentlySelectedSquare.currentlyEquippedPortrait.UpdateState(CharacterSelectPortraitState.Unselected);
        currentlySelectedSquare.UpdateSquareState(CharacterSelectPortraitSquareState.None);
        ResetState();
    }

    public void Btn_StopMoving() => ResetState();
    public void Btn_StopEquipping() => ResetState();
    
    
    
}
