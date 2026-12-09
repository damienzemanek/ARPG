using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[Serializable]
public abstract class BattleMutation : ScriptableObject
{
    [SerializeReference] public List<BattleMutationCondition> prerequisites = new();
    [FormerlySerializedAs("markStratDescDetail")] public string detail;

    // resolved before BeforeResolves on Actor
    public void Resolve(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        foreach (var prereq in prerequisites)
            if (!prereq.IsConditionMet(occupantCtx, actionCtx)) return;
        ResolveImplementation(occupantCtx, actionCtx);
    }

    public abstract void ResolveImplementation(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx);
}