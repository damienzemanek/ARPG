using AYellowpaper.SerializedCollections;
using Sirenix.OdinInspector;
using Sirenix.Utilities;

#if UNITY_EDITOR
using UnityEditor;
#endif

using UnityEngine;


[CreateAssetMenu(fileName = "EquipmentsData", menuName = "ARPG/SO/EquipmentsData")]
public class EquipmentsData : ScriptableObject
{
    public SerializedDictionary<string, EquipmentConfig> equipments = new();

    #if UNITY_EDITOR
    [Button]
    public void PopulateEquipments()
    {
        AssetDatabase.FindAssets("t:EquipmentConfig").ForEach(guid =>
        {
            var path = AssetDatabase.GUIDToAssetPath((string)guid);
            var cfg = AssetDatabase.LoadAssetAtPath<EquipmentConfig>(path);
            if (cfg == null || cfg.equipmentEffect == null)
            {
                Debug.LogError("EquipmentConfig or its effect is null for asset at path: " + path);
                return;
            }

            if (equipments.ContainsKey(cfg.equipmentEffect.effectName))
            {
                Debug.LogWarning("EquipmentConfig with name " + cfg.equipmentEffect.effectName + " already exists");
                return;
            }
            equipments.Add(cfg.equipmentEffect.effectName, cfg);
        });
    }
    #endif
    
}