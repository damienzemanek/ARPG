using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Sirenix.OdinInspector;
using System.Runtime.Serialization;
using AYellowpaper.SerializedCollections;
using UnityEngine.Serialization;

[Serializable]
public class BattlemodeEffectConfigInstance
{
    public SerializedDictionary<string, EffectDict.EffectData> effectData 
        => PersistentConfigurationDataHolder.Instance.effectDict.data;
    
    public enum EffectTime
    {
        Turn,
        Battle,
        Expedition,
    }
    
    public enum AddOccurance
    {
        None,
        BeforeAction,
        AfterAction,
    }


    public AddOccurance addOccurance;
    
    
    [SerializeReference] public BattlemodeEffectStrategyInstance defaultEffectStrategyValues;

    public string typeKey
    {
        get
        {
            if(defaultEffectStrategyValues != null) return defaultEffectStrategyValues.GetType().Name;
            return "NULL STRAT INSTANCE";
        }
    }

    [ShowInInspector] public string effectName
    {
        get
        {
            var ret = effectData.GetValueOrDefault(typeKey).name; 
            if (String.IsNullOrEmpty(ret)) ret = ""; return ret;
        }
    }
    public Sprite icon => effectData.GetValueOrDefault(typeKey).icon;
    public string description => effectData.GetValueOrDefault(typeKey).description;
    public BattlemodeEffectStrategyInstance CreateNewEffectInstance()
        => defaultEffectStrategyValues.Clone(this);
    
}


[Serializable]
public abstract class BattlemodeEffectStrategyInstance
{
    public abstract string effectName { get; }
    public static TChild CreateInstance<TChild>(
        int turnStacks,
        int battleStacks,
        int expeditionStacks,
        BattlemodeEffectConfigInstance.AddOccurance addOccurance) where TChild : BattlemodeEffectStrategyInstance
    {
        var instance = (TChild)Activator.CreateInstance(typeof(TChild));
        instance.cfg = new BattlemodeEffectConfigInstance();
        instance.cfg.defaultEffectStrategyValues = instance;
        instance.cfg.addOccurance = addOccurance;

        instance.ctx = new BattlemodeEffectStrategyCtx();
        instance.ctx.stackCtxs = new StackCtx[effectValuesLength];

        for (int i = 0; i < effectValuesLength; i++)
        {
            var effectTime = (BattlemodeEffectConfigInstance.EffectTime)i;

            int stacks = effectTime switch
            {
                BattlemodeEffectConfigInstance.EffectTime.Turn => turnStacks,
                BattlemodeEffectConfigInstance.EffectTime.Battle => battleStacks,
                BattlemodeEffectConfigInstance.EffectTime.Expedition => expeditionStacks,
                _ => 0
            };

            instance.ctx.stackCtxs[i] = new StackCtx
            {
                instanceEffectTime = effectTime,
                stacks = stacks,
                setStacksDirectly = false
            };
        }
        return instance;
    }

    public string GetEffectDetailText()
    {
        var durations = new List<string>();

        var turnStacks = HasStackCtx(BattlemodeEffectConfigInstance.EffectTime.Turn, out var turnSetStacksDirectly)
            ? GetStackCtx(BattlemodeEffectConfigInstance.EffectTime.Turn).stacks
            : 0;
        var battleStacks = HasStackCtx(BattlemodeEffectConfigInstance.EffectTime.Battle, out var battleSetStacksDirectly)
            ? GetStackCtx(BattlemodeEffectConfigInstance.EffectTime.Battle).stacks
            : 0;
        var permStacks = HasStackCtx(BattlemodeEffectConfigInstance.EffectTime.Expedition, out var permSetStacksDirectly)
            ? GetStackCtx(BattlemodeEffectConfigInstance.EffectTime.Expedition).stacks
            : 0;
        
        bool allZeros = turnStacks == 0 && battleStacks == 0 && permStacks == 0;

        if (permSetStacksDirectly && battleSetStacksDirectly && turnSetStacksDirectly && allZeros)
            return $"{effectName}: Reset All Stacks to 0";
        
        if (turnStacks > 0) durations.Add($"+{turnStacks} Turns");
        else if(turnSetStacksDirectly) durations.Add($"Set to {turnStacks} Turns");
        
        if (battleStacks > 0) durations.Add($"+{battleStacks} Battles");
        else if(battleSetStacksDirectly) durations.Add($"Set to {battleStacks} Battles");
        
        if (permStacks > 0) durations.Add($"+{permStacks} Expeditions");
        else if(permSetStacksDirectly) durations.Add($"Set to {permStacks} Expeditions");
        
        return durations.Count > 0
            ? $"{effectName}: {string.Join(", ", durations)}"
            : effectName;
    }
    
    public abstract int priority { get; }
    static int effectValuesLength = Enum.GetValues(typeof(BattlemodeEffectConfigInstance.EffectTime)).Length;
    public int stacksTotal => ctx.stackCtxs.Sum(stackCtx => stackCtx.stacks);

    public bool HasStackCtx(BattlemodeEffectConfigInstance.EffectTime effectTime, out bool setsStacksDirectly)
    {
        foreach (var s in ctx.stackCtxs)
        {
            if (s.instanceEffectTime != effectTime) continue;
            setsStacksDirectly = s.setStacksDirectly;
            return true;
        }
        setsStacksDirectly = false;
        return false;
    }

    public ref StackCtx GetStackCtx(BattlemodeEffectConfigInstance.EffectTime effectTime)
    {
        int indx = Array.FindIndex(ctx.stackCtxs, s => s.instanceEffectTime == effectTime);
        return ref ctx.stackCtxs[indx];
    }
    
    [Serializable, InlineProperty]
    public struct BattlemodeEffectStrategyCtx
    {
        public StackCtx[] stackCtxs;
        public BattlemodeEffectStrategyCtx() { }
    }

    [Serializable]
    public struct StackCtx
    {
        public BattlemodeEffectConfigInstance.EffectTime instanceEffectTime;
        public int stacks;
        public bool setStacksDirectly;
    }
    
    [NonSerialized] public BattlemodeEffectConfigInstance cfg;
    [SerializeField] public BattlemodeEffectStrategyCtx ctx;
    
    public abstract bool isSpecial { get; }

    
    public BattlemodeEffectStrategyInstance Clone(BattlemodeEffectConfigInstance cfg)
    {
        var clone = (BattlemodeEffectStrategyInstance)MemberwiseClone();

        clone.cfg = cfg;
        clone.ctx.stackCtxs = new StackCtx[effectValuesLength];

        bool cont = cfg.defaultEffectStrategyValues.ctx.stackCtxs == null ||
                    cfg.defaultEffectStrategyValues.ctx.stackCtxs.Length == 0;

        for (int i = 0; i < clone.ctx.stackCtxs.Length; i++)
        {
            var effectTime = (BattlemodeEffectConfigInstance.EffectTime)i;
            clone.ctx.stackCtxs[i] = new StackCtx
            {
                instanceEffectTime = effectTime,
                stacks = 0,
                setStacksDirectly = false
            };

            if (cont) continue;
            if (cfg.defaultEffectStrategyValues.HasStackCtx(effectTime, out _))
            {
                var defaultStackCtx = cfg.defaultEffectStrategyValues.GetStackCtx(effectTime);

                clone.ctx.stackCtxs[i].stacks = defaultStackCtx.stacks;
                clone.ctx.stackCtxs[i].setStacksDirectly = defaultStackCtx.setStacksDirectly;
            }
        }

        return clone;
    }
    
    protected void RemoveAllStacksOnLastHit(BattlemodeActionCtx actionCtx)
    {
        if (actionCtx.currentHitCount < actionCtx.maxHitCount) return;
        Debug.Log("[Critically Exposed] Removing stacks");
        GetStackCtx(BattlemodeEffectConfigInstance.EffectTime.Turn).stacks = 0;
        GetStackCtx(BattlemodeEffectConfigInstance.EffectTime.Battle).stacks = 0;
        GetStackCtx(BattlemodeEffectConfigInstance.EffectTime.Expedition).stacks = 0;
    }

    public void ProgressiveStackRemoval(BattlemodeActionCtx actionCtx, int amount)
    {
        for (int i = 1; i <= amount; i++)
        {
            ref var turnStacks = ref GetStackCtx(BattlemodeEffectConfigInstance.EffectTime.Turn).stacks;
            if (turnStacks > 0)
            {
                turnStacks--;
                continue;
            }
            
            ref var battleStacks = ref GetStackCtx(BattlemodeEffectConfigInstance.EffectTime.Battle).stacks;
            if (battleStacks > 0)
            {
                battleStacks--;
                continue;
            }

            ref var expeditionStacks = ref GetStackCtx(BattlemodeEffectConfigInstance.EffectTime.Expedition).stacks;
            if (expeditionStacks > 0)
            {
                expeditionStacks--;
            }
            else
                Debug.Log("No more stacks of Mark to Consume");

        }
    }
    
    // Resolve Occurances
    // ------------------
    // BeforeHitByAction,
    // AfterHitByAction,
    // BeforeActing,
    // AfterActing,
    // AfterTurnEnds,
    // StartOfBattle
    
    // These all mutate directly cause the ctxs are classes


    #region ------- HIT ------------

    public virtual BattlemodeActionCtx TargetResolveEffectBeforeHitByActionRetargetCapable(
        OccupantCtx occupantCtx,
        BattlemodeActionCtx actionCtx) => actionCtx;
    
        public virtual BattlemodeActionCtx TargetResolveEffectBeforeHitByAction(
            OccupantCtx occupantCtx,
            BattlemodeActionCtx actionCtx) => actionCtx;
        
        
        public virtual BattlemodeActionCtx ResolveEffectAfterHitByAction(
            OccupantCtx occupantCtx,
            BattlemodeActionCtx actionCtx) => actionCtx;

    #endregion


    #region --------- ACT -------------

        // This one gets pre-resolved,
        // Player: resolves when CombatUI is opened
        // Enemy: resolved before acting, and before `ResolveEffectRightBeforeActing`
        public virtual BattlemodeActionCtx ResolveEffectPreBeforeActing(
            OccupantCtx occupantCtx,
            BattlemodeActionCtx actionCtx) => actionCtx;
        
        public virtual BattlemodeActionCtx ResolveEffectRightBeforeActing(
            OccupantCtx occupantCtx,
            BattlemodeActionCtx actionCtx) => actionCtx;
        
        public virtual BattlemodeActionCtx ResolveEffectAfterActing(
            OccupantCtx occupantCtx,
            BattlemodeActionCtx actionCtx) => actionCtx;

    #endregion


    public virtual BattlemodeActionCtx ResolveEffectRightBeforeQueued(
        OccupantCtx occupantCtx,
        BattlemodeActionCtx actionCtx) => actionCtx;
    
    public void ResolveEffectAfterTurnEnds(OccupantCtx occupantCtx, BattleTile tile)
    {
        ref var stackCtx = ref GetStackCtx(BattlemodeEffectConfigInstance.EffectTime.Turn);
        stackCtx.stacks--;
        stackCtx.stacks = Mathf.Max(0, stackCtx.stacks);
        ResolveEffectAfterTurnEndsImplementation(occupantCtx, tile);
    }
    
    public virtual void ResolveEffectAfterTurnStartsImplementation(
        OccupantCtx occupantCtx, BattleTile tile) { }
    
    public virtual void ResolveEffectAfterTurnEndsImplementation(
        OccupantCtx occupantCtx, BattleTile tile) { }
    
    public virtual BattlemodeActionCtx ResolveEffecStartOfBattle(
        OccupantCtx occupantCtx,
        BattlemodeActionCtx actionCtx) => actionCtx;
    
    public virtual BattlemodeActionCtx ResolveEffectWhenAddedBeforeAction(
        OccupantCtx occupantCtx,
        BattlemodeActionCtx actionCtx) => actionCtx;
    
    public virtual BattlemodeActionCtx ResolveEffectWhenAddedAfterAction(
        OccupantCtx occupantCtx,
        BattlemodeActionCtx actionCtx) => actionCtx;
}


// A strategy is instantiated for every ctx, oh well i will change later probably