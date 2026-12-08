using System;
using Sirenix.OdinInspector;
using UnityEngine;

[Serializable]
public struct InterfaceCasted<TInterface> where TInterface: class
{
    [HideInInspector, SerializeField] MonoBehaviour _casted;
    [ShowInInspector] public MonoBehaviour casted
    {
        get => _casted;
        set
        {
            if(value == null) { Debug.LogError("Casted object is null."); return;}
            if (!interfaceType.Type.IsInstanceOfType(value)) { Debug.LogError("Casted object is not of the correct type."); return; }
            _casted = value;
        }
    }
    public TypeSerialized<TInterface> interfaceType;
    public TInterface GetCasted
    {
        get
        {   
            if(casted is TInterface t) return t;
            Debug.LogError("Casted object is not of the correct type.");
            return default;
        }
    }
}