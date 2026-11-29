using System;
using System.Linq;
using UnityEngine;

[Serializable]
public abstract class MarkStrategyPrerequisite
{
    public string markStratDescDetail;
    public abstract bool IsConditionMet(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx);
}

[Serializable]
public sealed class IsGuarding : MarkStrategyPrerequisite
{
    public override bool IsConditionMet(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        if (occupantCtx is not BattlerOccupantCtx boc) return false;
        var guarding = boc.currentEffects.FirstOrDefault(e => e.effectName == "Guarding");
        return guarding != null;
    }
}