using System;
using System.Collections.Generic;
using System.Linq;
using EMILtools.Extensions;
using Sirenix.OdinInspector;
using UnityEngine;
using static BattlemodeEffectConfigInstance.EffectTime;

[Serializable]
public sealed class BattlemodeEffectStrategy_Vulnerable : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Vulnerable";
    public override int priority => 1;
    public override bool isSpecial => false;

    public override BattlemodeActionCtx TargetResolveEffectBeforeHitByAction(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        var newDmgVal = Mathf.CeilToInt(actionCtx.dmg * 1.5f); // *1.5, or 50% more dmg taken
        actionCtx.dmg = newDmgVal;
        return actionCtx;
    }
}


[Serializable]
public sealed class BattlemodeEffectStrategy_Resilient : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Resilient";
    public override int priority => 1;
    public override bool isSpecial => false;

    public override BattlemodeActionCtx TargetResolveEffectBeforeHitByAction(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        var newDmgVal = Mathf.CeilToInt(actionCtx.dmg - (actionCtx.dmg * 0.5f)); // *1.5, or 50% more dmg taken
        actionCtx.dmg = newDmgVal;
        return actionCtx;
    }
}


[Serializable]
public sealed class BattlemodeEffectStrategy_Stun : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Stun";
    public override int priority => 1;
    public override bool isSpecial => false;

    public override BattlemodeActionCtx ResolveEffectPreBeforeActing(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        actionCtx.stunned = true;
        return actionCtx;
    }
}


[Serializable]
public sealed class BattlemodeEffectStrategy_Guarded : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Guarded";
    public override int priority => 10; // higher => evaluated first
    public override bool isSpecial => false;
    public GuardedStrategyCtx guardedStrategyCtx;
    
    public struct GuardedStrategyCtx
    {
        public BattlerOccupantCtx guardingBattlerCtx;
        public GuardedStrategyCtx() { }
    }

    public override BattlemodeActionCtx TargetResolveEffectBeforeHitByActionRetargetCapable(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        var tiles = BattleTracker.Instance.grid.GetAllTiles();
        BattleTile guardedByTile = tiles.FirstOrDefault(t => ReferenceEquals(t.occupantCtx, guardedStrategyCtx.guardingBattlerCtx));
        //BattleTile guardedByTile = tiles.FirstOrDefault(t => t.occupantCtx == guardedStrategyCtx.guardingBattlerCtx);
        
        if (guardedByTile == null) // dead, so remove all stacks of being guarded by this particular now dead char
        {
            Debug.Log("[Guarded] Guarding Battler is dead, removing all stacks");
            RemoveAllStacksOnLastHit(actionCtx);
            return actionCtx;
        }

        actionCtx.retarget = true;
        actionCtx.targetedTile = guardedByTile;
        return actionCtx;
    }
}

[Serializable]
public sealed class BattlemodeEffectStrategy_Guarding : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Guarding";
    public override int priority => 10; // higher => evaluated first
    public override bool isSpecial => false;
    public GuardingStrategyCtx guardingStrategyCtx;
    
    BattlemodeEffectStrategy_Guarded newGuardedEffect => CreateInstance<BattlemodeEffectStrategy_Guarded>
        (GetStackCtx(Turn).stacks,
            GetStackCtx(Battle).stacks, 
            GetStackCtx(Expedition).stacks, 
            BattlemodeEffectConfigInstance.AddOccurance.AfterAction);
    
    public struct GuardingStrategyCtx
    {
        public BattlerOccupantCtx guardedBattlerCtx;      
        public GuardingStrategyCtx() { }
    }

    public override BattlemodeActionCtx ResolveEffectWhenAddedAfterAction(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        //target will still be the ally we selected
        if (actionCtx.targetedTile.occupantCtx is not BattlerOccupantCtx boc) return actionCtx;

        if (occupantCtx is not BattlerOccupantCtx actorBoc) return actionCtx;

        var _newGuardedEffect = newGuardedEffect;
        _newGuardedEffect.guardedStrategyCtx.guardingBattlerCtx = actorBoc;
        
        var alreadyHasGuarding = boc.currentEffects.FirstOrDefault(e => e.effectName == "Guarding");
        if(alreadyHasGuarding == null)
            boc.currentEffects.Add(_newGuardedEffect);
        else
        {
            alreadyHasGuarding.GetStackCtx(Turn).stacks += GetStackCtx(Turn).stacks;
            alreadyHasGuarding.GetStackCtx(Battle).stacks += GetStackCtx(Battle).stacks;
            alreadyHasGuarding.GetStackCtx(Expedition).stacks += GetStackCtx(Expedition).stacks;
        }
        
        guardingStrategyCtx.guardedBattlerCtx = boc;
        Debug.Log("[Guarding] Guarding Battler is now guarding");
        
        return actionCtx;
    }
}


[Serializable]
public sealed class BattlemodeEffectStrategy_Swift : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Swift";
    public override int priority => 1;
    public override bool isSpecial => false;
    public SwiftStrategyCtx swiftStrategyCtx;

    public override BattlemodeActionCtx ResolveEffectPreBeforeActing(
        OccupantCtx occupantCtx,
        BattlemodeActionCtx actionCtx)
    {
        Debug.Log("[SP EFFECT] Swift: Resolving");
        if(swiftStrategyCtx.usedThisRound) return actionCtx;

        Debug.Log("[SP EFFECT] Swift: Proc`d");
        actionCtx.intentionsDelta += 1;
        actionCtx.ap -= 2;
        if(actionCtx.ap < 0) 
            actionCtx.ap = 0;
        
        return actionCtx;
    }


    public override BattlemodeActionCtx ResolveEffectAfterActing(
        OccupantCtx occupantCtx, 
        BattlemodeActionCtx actionCtx)
    {
        Debug.Log("[SP EFFECT] Swift: Used. Closing");
        swiftStrategyCtx.usedThisRound = true;
        return actionCtx;
    }
    
    public struct SwiftStrategyCtx 
    {
        public bool usedThisRound = false;

        public SwiftStrategyCtx() { }
    }

    public override void ResolveEffectAfterTurnEndsImplementation(OccupantCtx occupantCtx, BattleTile tile)
    {
        Debug.Log("[SP EFFECT] Swift: Turn Ends");
        swiftStrategyCtx.usedThisRound = false;
    }
}


/// <summary>
/// Inteded Behaviour: The only situation where stacks survive is when an attack successfully crits AND applies Body Compromised.
/// </summary>
[Serializable]
public sealed class BattlemodeEffectStrategy_CriticalAvaliable : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Critical Avaliable";
    public override int priority => 3;
    public override bool isSpecial => false;

    public override BattlemodeActionCtx ResolveEffectRightBeforeActing(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        
        // Crits cannot target the self or allys
        switch (actionCtx.cfg.roleTarget) {
            case BattlemodeActionConfig.Role.Self: return actionCtx; 
            case BattlemodeActionConfig.Role.Ally: return actionCtx;
            case BattlemodeActionConfig.Role.Team: return actionCtx; }

        if(stacksTotal == 0) return actionCtx;
        
        bool appliedBodyCompromiseAttack = actionCtx.cfg.effectsToApplyToTarget.Any(e => e.defaultEffectStrategyValues is BattlemodeEffectStrategy_BodyCompromised);
        actionCtx.hasCritChance = true;

        if (actionCtx.critChanceCalculatedAlready)
        {
            if (!appliedBodyCompromiseAttack || !actionCtx.critHit)
                RemoveAllStacksOnLastHit(actionCtx);
            return actionCtx;
        }

        if (stacksTotal >= 1) actionCtx.critChanceCalculatedAlready = true;
        if (stacksTotal == 1)
        {
            if (!actionCtx.critHit)
                actionCtx.critHit = UnityEngine.Random.Range(0, 100) < 50;

        }
        else if (stacksTotal > 1) actionCtx.critHit = true;
        
        if(actionCtx.critHit) Debug.Log("[Critical Avaliable] Crit hit!");
        else Debug.Log("[Critical Avaliable] Crit missed!");
        
        if (!appliedBodyCompromiseAttack || !actionCtx.critHit)
            RemoveAllStacksOnLastHit(actionCtx);
        return actionCtx;
    }
}

[Serializable]
public sealed class BattlemodeEffectStrategy_CriticallyExposed : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Critically Exposed";

    public override int priority => 2;
    public override bool isSpecial => false;

    public override BattlemodeActionCtx TargetResolveEffectBeforeHitByAction(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        // Crits cannot target the self or allys
        switch (actionCtx.cfg.roleTarget) {
            case BattlemodeActionConfig.Role.Self: return actionCtx; 
            case BattlemodeActionConfig.Role.Ally: return actionCtx;
            case BattlemodeActionConfig.Role.Team: return actionCtx; }

        if(stacksTotal == 0) return actionCtx;
        actionCtx.hasCritChance = true;
        if (actionCtx.critChanceCalculatedAlready)
        {
            RemoveAllStacksOnLastHit(actionCtx);
            return actionCtx;
        }
        
        if (stacksTotal >= 1) actionCtx.critChanceCalculatedAlready = true;
        if (stacksTotal == 1)
        {
            if (!actionCtx.critHit)
                actionCtx.critHit = UnityEngine.Random.Range(0, 100) < 50;
        }
        else if (stacksTotal > 1) actionCtx.critHit = true;
        
        if(actionCtx.critHit) Debug.Log("[Critically Exposed] Crit hit!");
        else Debug.Log("[Critically Exposed] Crit missed!");
        
        RemoveAllStacksOnLastHit(actionCtx);
        return actionCtx;
        
    }
    
}

[Serializable]
public sealed class BattlemodeEffectStrategy_MoveLocked : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Move Locked";

    public override int priority => 1;
    public override bool isSpecial => false;

    public override BattlemodeActionCtx ResolveEffectPreBeforeActing(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        ref var movementCfgInstanced = ref actionCtx.movementCfgInstanced;
        if (movementCfgInstanced.amount > 0) movementCfgInstanced.amount = 0;
        return actionCtx;
    }

    public override BattlemodeActionCtx ResolveEffectRightBeforeQueued(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        ref var targetingCfgInstanced = ref actionCtx.targetingCfgInstanced;
        if (actionCtx.cfg.actionName == "Move")
            targetingCfgInstanced.targetingPatternAdditive = BattlemodeActionConfig.TargetingPattern.None;
        return actionCtx;
    }
}

[Serializable ]
public sealed class BattlemodeEffectStrategy_BodyCompromised : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Body Compromised";
    public override int priority => 0; // Last, should happen after critically exposed caluclates, to check if the crit hit
    public override bool isSpecial => false;
    
    public override BattlemodeActionCtx TargetResolveEffectBeforeHitByAction(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        if (!actionCtx.hasCritChance) return actionCtx;
        if (actionCtx.bodyPartAlreadyBrokenThisAction || !actionCtx.critHit)
        {
            RemoveAllStacksOnLastHit(actionCtx);
            return actionCtx;
        }
        
        if (UnityEngine.Random.Range(0, 100) < 50)
        {
            actionCtx.brokenBodyPart = actionCtx.cfg.targetedBodyPart;
            Debug.Log("[Body Compromised] BONE BREAK! : " + actionCtx.brokenBodyPart + " is broken");
        }
        else
            Debug.Log("[Body Compromised] No bone break : " + actionCtx.brokenBodyPart + " is not broken");
        
        
        RemoveAllStacksOnLastHit(actionCtx);
        return actionCtx;
        
        
    }
}

// next attack armor peirces and does +50% DMG, removed on use
[Serializable]
public sealed class BattlemodeEffectStrategy_Piercing : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Piercing";

    public override int priority => 1; // Higher number, the higher priority, the earlier it goes
    public override bool isSpecial => false;
    BattlemodeEffectStrategy_Stagnation newStagnationEffect => CreateInstance<BattlemodeEffectStrategy_Stagnation>
        (1, 0, 0, BattlemodeEffectConfigInstance.AddOccurance.AfterAction);

    public override BattlemodeActionCtx ResolveEffectRightBeforeActing(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        actionCtx.isArmorPiercing = true;
        actionCtx.deltaDmgMultiplier += 50;
        RemoveAllStacksOnLastHit(actionCtx);
        if (actionCtx.cfg.actionName == "Cleave Legs") // change to: if has body compromise, add stagnation
        {
            actionCtx.additionalEffectsToApplyToTarget ??= new List<BattlemodeEffectStrategyInstance>();
            actionCtx.additionalEffectsToApplyToTarget.Add(newStagnationEffect);
        }
        return actionCtx;
    }
}

[Serializable]
public sealed class BattlemodeEffectStrategy_Stagnation : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Stagnation";

    public override int priority => 1; 
    public override bool isSpecial => false;

    public override BattlemodeActionCtx ResolveEffectPreBeforeActing(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        bool increaseAP = UnityEngine.Random.Range(0, 100) < 40;
        if (increaseAP)
            actionCtx.apDelta += stacksTotal;
        return actionCtx;
    }
}



[Serializable]
public sealed class BattlemodeEffectStrategy_Mark : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Mark";

    public override int priority => 1;  // Higher number, the higher priority, the earlier it goes
    public override bool isSpecial => false;
    
    public override BattlemodeActionCtx TargetResolveEffectBeforeHitByAction(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        if (!actionCtx.cfg.actionQualifier.HasFlag(BattlemodeActionConfig.ActionQualifier.MarkHit)) return actionCtx;
        if (stacksTotal <= 0) return actionCtx;
        
        if (actionCtx.markStrategies != null && actionCtx.markStrategies.Count > 0)
        {
            foreach (var strat in actionCtx.markStrategies)
                strat.Resolve(occupantCtx, actionCtx);

            if (actionCtx.currentHitCount < actionCtx.maxHitCount) return actionCtx;
            if (actionCtx.cfg.actionQualifier.HasFlag(BattlemodeActionConfig.ActionQualifier.ConsumeMark))
                ProgressiveStackRemoval(actionCtx, 1);
        }
        else Debug.LogError("MarkHit Action hit marked target, no mark strategy set");
        
        return actionCtx;
    }
}


[Serializable]
public sealed class BattlemodeEffectStrategy_Bleed : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Bleed";

    public override int priority => 1;
    public override bool isSpecial => false;

    public override void ResolveEffectAfterTurnEndsImplementation(OccupantCtx occupantCtx, BattleTile tile)
    {
        if (occupantCtx is not BattlerOccupantCtx boc) return;
        boc.occObject.battlerDisplayGenerator.GenerateNumberDisplay(stacksTotal, false, BattlemodeActionConfig.ActionIdentifier.Attack);
        boc.currentHp -= stacksTotal;
        tile.UpdateTransientStats();
    }
}

[Serializable]
public sealed class BattlemodeEffectStrategy_Decay : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Decay";

    public override int priority => 1;
    public override bool isSpecial => false;

    public override void ResolveEffectAfterTurnEndsImplementation(OccupantCtx occupantCtx, BattleTile tile)
    {
        if (occupantCtx is not BattlerOccupantCtx boc) return;
        boc.occObject.battlerDisplayGenerator.GenerateNumberDisplay(stacksTotal, false, BattlemodeActionConfig.ActionIdentifier.Attack);
        boc.currentHp -= stacksTotal;
        tile.UpdateTransientStats();
    }
}
