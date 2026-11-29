using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Apply Effects Strategy", menuName = "ARPG/SO/Mark Strategy/Apply Effects Chance")]
public class ApplyEffectsChance : MarkStrategy
{
    public enum ApplyToType
    {
        Self,
        Target,
    }
    
    [Serializable]
    public class EffectApplyChance<TStrategyType> where TStrategyType : BattlemodeEffectStrategyInstance
    {
        [Range(0, 100)] public float chance; 
        public ApplyToType applyTo;
        public int turnStacks, battleStacks, expeditionStacks;
        public TypeSerialized<BattlemodeEffectStrategyInstance> effect;
        public TStrategyType newEffect => BattlemodeEffectStrategyInstance.CreateInstance<TStrategyType>
            (turnStacks, battleStacks, expeditionStacks, BattlemodeEffectConfigInstance.AddOccurance.AfterAction);
    }
    
    [SerializeReference] public List<EffectApplyChance<BattlemodeEffectStrategyInstance>> Effects;

    public override void ResolveMarkStrategyImplementation(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        string effectsAdded = "";
        foreach (var eff in Effects)
        {
            bool hit = UnityEngine.Random.Range(0, 100) < eff.chance;
            if(!hit) continue;
            var addTo = eff.applyTo == ApplyToType.Target ? actionCtx.additionalEffectsToApplyToTarget : actionCtx.additionalEffectsToApplyToActor;
            addTo.Add(eff.newEffect);
            effectsAdded += $"{eff.newEffect.GetType().Name} ";
        }
        
        Debug.Log("Mark Strategy Resolved " + name + $"Effects: {effectsAdded}");
    }
}
