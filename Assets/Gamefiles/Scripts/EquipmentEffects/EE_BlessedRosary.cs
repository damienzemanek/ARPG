using System;
using Unity.VisualScripting;
using UnityEngine;
using Random = UnityEngine.Random;

[Serializable]
public class EE_BlessedRosary : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Blessed Rosary";

    public override int priority => 1;

    public override bool isSpecial => false;

    // 50% chance of preventing death and come back with 1 HP. Twice per battle.

    int maxTriggerCount = 2;
    int triggerCount = 0;

    public override BattlemodeActionCtx ResolveEffectAfterHitByAction(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        if (occupantCtx is not BattlerOccupantCtx battlerOccupantCtx)
        {
            Debug.LogWarning("Trying to apply EE_BlessedRosary effect to non-battler occupant");
            return actionCtx;
        }

        if (battlerOccupantCtx.currentHp <= 0 && triggerCount < maxTriggerCount)
        {
            Debug.Log("EE_BlessedRosary: Attempting Preventing death and coming back with 1 HP");
            if (Random.value < 0.5f)
            {
                Debug.Log("EE_BlessedRosary: PROC'D!");
                battlerOccupantCtx.currentHp = 1;
                triggerCount++;
            }
            else
                Debug.Log("EE_BlessedRosary: DID NOT PROC!");
        }
        return actionCtx;
    }
}
