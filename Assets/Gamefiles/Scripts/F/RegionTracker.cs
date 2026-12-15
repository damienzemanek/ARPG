using System;
using System.Collections.Generic;
using DesignPatterns.CreationalPatterns;
using EMILtools.Design_Patterns.Creational_Patterns.CreationalPatterns;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using static PlayerEvents;

public class RegionTracker : Singleton<RegionTracker>
{
    [Serializable]
    public class SpawnLocation
    {
        [ReadOnly] public string id;
        public Transform point;
    }
    
    [Required] public RegionData regionData;
    public SubRegion currentSubRegion;
    public List<SpawnLocation> spawnLocations;
    public EmilEvent<GameObject, PlayerEvent> OnSpawnPlayer;

    void OnValidate() => ValidateSpawnLocations();

    public void Start()
    {
        ValidateSpawnLocations();
        SaverService.Instance.GetSaverAndData<ARPG_SavedDataSO>(out _, out var data);
        if (!data.returningPlayer) SessionData.Instance.currentPlayerEvent = PlayerEvent.NewPlayerSpawn;
        else if(SessionData.Instance.currentPlayerEvent == PlayerEvent.None)
            SessionData.Instance.currentPlayerEvent = PlayerEvent.MostRecentPosition;
        
        SpawnPlayer(SessionData.Instance.currentPlayerEvent);
    }

    [Button]
    void ValidateSpawnLocations()
    {
        spawnLocations ??= new List<SpawnLocation>();
        for (int i = 0; i < regionData.regionSpawnLocationTags.Count; i++)
        {
            if(spawnLocations.Count <= i) spawnLocations.Add(new SpawnLocation());
            spawnLocations[i].id = regionData.regionSpawnLocationTags[i];
        }
    }

    void SpawnPlayer(PlayerEvent playerEvent)
    {
        var spawnID = SessionData.Instance.desiredSpawnLocationID;
        var spawn = spawnLocations.Find(x => x.id == spawnID);
        if(spawn == null) { Debug.LogError($"Could not find spawn location {spawnID} in {regionData.regionName}");
            return; }

        var prefab = PersistentConfigurationDataHolder.Instance.prefabData.playerPrefab;
        var player = Instantiate(prefab, spawn.point.position, spawn.point.rotation)
            .GetComponentInChildren<PlayerInstance>().gameObject;

        PersistentConfigurationDataHolder.Instance.sceneLoadInMethod.FadeInScreen();
        OnSpawnPlayer?.Invoke(player, playerEvent);
    }

    public void EnteredSubRegion(SubRegion subRegion)
    {
        if(currentSubRegion != null)
            if (currentSubRegion.regionName == subRegion.regionName) return;
        currentSubRegion = subRegion;
        RegionUI.Instance.DisplaySubRegion(subRegion.regionName, regionData.regionName, subRegion.dangerLevel);
    }
}