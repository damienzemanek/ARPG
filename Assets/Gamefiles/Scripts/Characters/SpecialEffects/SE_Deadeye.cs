using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public sealed class SE_Deadeye : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Killshot";
    public override int priority => 1;
    public override bool isSpecial => true;

    public override BattlemodeActionCtx ResolveEffectPreBeforeActing(
        OccupantCtx occupantCtx, 
        BattlemodeActionCtx actionCtx)
    {
        Debug.Log("[SP EFFECT] Killshot: Resolving");
        if (occupantCtx is not BattlerOccupantCtx battlerOccupantCtx)
        {
            Debug.LogWarning("Trying to apply Killshot effect to non-battler occupant");
            return actionCtx;
        }
        if (actionCtx.cfg.actionName != "Killshot") return actionCtx;
        if (stacksTotal <= 0) return actionCtx;
        actionCtx.deltaDmgMultiplier += (100 * stacksTotal);
        if(stacksTotal > 1)
            actionCtx.apDelta += stacksTotal - 1;
        Debug.Log("[SP EFFECT] Killshot: Resolved, AP Delta: " + actionCtx.apDelta + "");

        return actionCtx;
    }
}
[Serializable]
public sealed class SE_Solemnity : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Solemnity";
    public override int priority => 1;
    public override bool isSpecial => true;
    
    public override BattlemodeActionCtx ResolveEffectPreBeforeActing(
        OccupantCtx occupantCtx, 
        BattlemodeActionCtx actionCtx)
    {
        Debug.Log("[SP EFFECT] Solemnity: Resolving");
        if (occupantCtx is not BattlerOccupantCtx battlerOccupantCtx)
        {
            Debug.LogWarning("Trying to apply Solemnity effect to non-battler occupant");
            return actionCtx;
        }
        if (actionCtx.cfg.actionName != "Auxilium") return actionCtx;
        if (stacksTotal <= 0) return actionCtx;
        
        actionCtx.deltaHealMultiplier += (15 * stacksTotal);
        
        Debug.Log("[SP EFFECT] Solemnity: Resolved, AP Delta: " + actionCtx.apDelta + "");

        return actionCtx;
    }
}


// Attacks that consume mark will apply 2 additional marks to the target. 
// Which essentially extends the mark duration by 1 and this turn.
[Serializable]
public sealed class SE_DoubleJeopardy : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Double Jeopardy";
    public override int priority => 1;
    public override bool isSpecial => true;
    BattlemodeEffectStrategy_Mark newMarkEffect => CreateInstance<BattlemodeEffectStrategy_Mark>
        (2, 0, 0, BattlemodeEffectConfigInstance.AddOccurance.AfterAction);

    public override BattlemodeActionCtx ResolveEffectAfterActing(
        OccupantCtx occupantCtx, 
        BattlemodeActionCtx actionCtx)
    {
        if(stacksTotal <= 0) return actionCtx;
        Debug.Log("[SP EFFECT] Double Jeopardy: Resolving");
        if (!actionCtx.cfg.actionQualifier.HasFlag(BattlemodeActionConfig.ActionQualifier.ConsumeMark)) return actionCtx;
        Debug.Log("[SP EFFECT] Double Jeopardy: Guard Clause Passed, Applying: Adding 2 Marks to target");
        actionCtx.additionalEffectsToApplyToTarget ??= new List<BattlemodeEffectStrategyInstance>();
        actionCtx.additionalEffectsToApplyToTarget.Add(newMarkEffect);
        RemoveAllStacksOnLastHit(actionCtx);
        return actionCtx;
    }
    
}


[Serializable]
public sealed class SE_Psiosis : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Psiosis";
    public override int priority => 1;
    public override bool isSpecial => true;
    
    BattlemodeEffectStrategy_Decay NewDecayWithStacks(int turnStacks) => CreateInstance<BattlemodeEffectStrategy_Decay>
        (turnStacks, 0, 0, BattlemodeEffectConfigInstance.AddOccurance.AfterAction);
    
    public override BattlemodeActionCtx ResolveEffectRightBeforeActing(
        OccupantCtx occupantCtx, 
        BattlemodeActionCtx actionCtx)
    {
        Debug.Log("[SP EFFECT] Psiosis: Resolving");
        if (occupantCtx is not BattlerOccupantCtx battlerOccupantCtx)
        {
            Debug.LogWarning("Trying to apply Psiosis effect to non-battler occupant");
            return actionCtx;
        }
        if (actionCtx.cfg.actionName != "Mind Rend") return actionCtx;
        if (stacksTotal <= 0) return actionCtx;
        
        actionCtx.additionalEffectsToApplyToTarget ??= new List<BattlemodeEffectStrategyInstance>();
        actionCtx.additionalEffectsToApplyToTarget.Add(NewDecayWithStacks(stacksTotal));
        
        RemoveAllStacksOnLastHit(actionCtx);
        
        Debug.Log("[SP EFFECT] Pisosis: Resolved after using action `Mind Rend`, Added Decay: " + stacksTotal + "");

        return actionCtx;
    }
}
