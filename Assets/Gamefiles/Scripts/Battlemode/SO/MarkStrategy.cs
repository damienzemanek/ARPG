using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public abstract class MarkStrategy : ScriptableObject
{
    [SerializeReference] public List<MarkStrategyPrerequisite> prerequisites = new();
    public string markStratDescDetail;

    public void ResolveMarkStrategy(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        foreach (var prereq in prerequisites)
            if (!prereq.IsConditionMet(occupantCtx, actionCtx)) return;
        ResolveMarkStrategyImplementation(occupantCtx, actionCtx);
    }

    public abstract void ResolveMarkStrategyImplementation(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx);
}