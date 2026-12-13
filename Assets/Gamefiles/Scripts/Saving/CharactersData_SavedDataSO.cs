using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Scripting;

[Preserve]
[CreateAssetMenu(fileName = "Characters Saved Data", menuName = "ARPG/SO/SavedData/Characters")]
public class CharactersData_SavedDataSO : SavedDataSO
{
    static readonly TypeSerialized<Type> _subType = new(typeof(CharactersData_SavedDataSO));
    public override TypeSerialized<Type> subType => _subType;
    
    public override string pathName => "Characters_SavedData";
    public override SavedDataSO CreateNewData() => CreateInstance<CharactersData_SavedDataSO>();
    
    public override void MigrateData(int oldVersion)
    {
        //noop for now
    }

    public override void ResetDataOptionalInternal()
    {
        if(currentCharacterConfigurations == null) Debug.LogError("No character configurations set");
        AddCharacterFromConfigurations(currentCharacterConfigurations);
    }

    [Preserve]
    [Serializable]
    public class CharacterData
    {
        [ReadOnly] public string characterConfigName;
        [ReadOnly] public bool hasCharacter = false;
        [ReadOnly] public int level = 1;
        [ReadOnly] public bool equipped;
        [ReadOnly] public List<string> equippedActions;
        [ReadOnly] public List<string> equippedEquipment;
        public int col, row;

        public CharacterConfig GetConfig(string characterName)
        {
            var get = PersistentConfigurationDataHolder.Instance.characterConfigs.characterConfigs.GetValueOrDefault(characterName);
            if(get == null) Debug.LogError($"No character config found for {characterName}"); return get;
        }
    }


    [ReadOnly, SerializeField] public CharacterConfigurations currentCharacterConfigurations;
    public List<CharacterData> charactersData = new();
    [ReadOnly] public List<string> alreadyEquippedEquipment;


    public CharacterData GetCharacterData(CharacterConfig character)
    {
        if(character == null) Debug.LogError("No character config provided");
        var ret = GetCharacterData(character.occupantName);
        if(ret == null) Debug.LogError($"No character data found for {character.occupantName}");
        return ret;
    }

    public CharacterData GetCharacterData(string characterName)
    {
        var ret = charactersData.FirstOrDefault(c => c.characterConfigName == characterName);
        if(ret == null) Debug.LogError($"No character data found for {characterName}");
        return ret;
    }

    [Button] public void AddCharacterFromConfigurations(CharacterConfigurations configs)
    {
        this.currentCharacterConfigurations = configs;
        charactersData.Clear();
        foreach (var character in configs.characterConfigs)
        {
            var data = new CharacterData { characterConfigName = character.Key };
            charactersData.Add(data);
        }
    }
}