using System;
using UnityEngine;

[Serializable]
public class EE_ClockworkPendant : BattlemodeEffectStrategyInstance
{
    public override string effectName => "Clockwork Pendant";

    public override int priority => 1;

    public override bool isSpecial => false;

    // If the character has 0 AP at the end of turn, gain 1 AP at the start of next turn.

    public bool isOutOfAP = false;

    public override void ResolveEffectAfterTurnEndsImplementation(OccupantCtx occupantCtx, BattleTile tile)
    {
        if(occupantCtx is not BattlerOccupantCtx battlerOccupantCtx) {
            Debug.LogWarning("Trying to apply EE_ClockworkPendant effect to non-battler occupant");
            return; }
        if(battlerOccupantCtx is not CharacterOccupantCtx characterOccupantCtx) {
            Debug.LogWarning("Trying to apply EE_ClockworkPendant effect to non-character battler occupant");
            return; }

        if (characterOccupantCtx.currentAP <= 0)
            isOutOfAP = true;
    }

    public override void ResolveEffectAfterTurnStartsImplementation(OccupantCtx occupantCtx, BattleTile tile)
    {
        if(occupantCtx is not BattlerOccupantCtx battlerOccupantCtx) {
            Debug.LogWarning("Trying to apply EE_ClockworkPendant effect to non-battler occupant");
            return; }
        if(battlerOccupantCtx is not CharacterOccupantCtx characterOccupantCtx) {
            Debug.LogWarning("Trying to apply EE_ClockworkPendant effect to non-character battler occupant");
            return; }

        Debug.Log("Applying EE_ClockworkPendant effect, current AP is : " + characterOccupantCtx.currentAP + "");
        if (isOutOfAP)
        {
            characterOccupantCtx.currentAP += 1;
            isOutOfAP = false;
            Debug.Log("Applied EE_ClockworkPendant effect, current AP is now: " + characterOccupantCtx.currentAP);
        }
    }

}
