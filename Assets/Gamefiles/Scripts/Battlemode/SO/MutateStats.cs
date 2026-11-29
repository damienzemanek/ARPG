using UnityEngine;

[CreateAssetMenu(fileName = "Mutate Stats Mark Strategy", menuName = "ARPG/SO/Mark Strategy/Mutate Stats")]
public class MutateStats : MarkStrategy
{
    public int dmgMultDelta;
    public int healMultDelta;
    public int armorMultDelta;
    public int apDelta;
    public int hitCountDelta;

    public override void ResolveMarkStrategyImplementation(OccupantCtx occupantCtx, BattlemodeActionCtx actionCtx)
    {
        actionCtx.deltaDmgMultiplier += dmgMultDelta;
        actionCtx.deltaHealMultiplier += healMultDelta;
        actionCtx.deltaArmorMultiplier += armorMultDelta;
        actionCtx.apDelta += apDelta;
        actionCtx.hitCountDelta += hitCountDelta;
        
        
        Debug.Log("Mark Strategy Resolved " + name + $"Deltas: DMG: {dmgMultDelta} Heal: {healMultDelta} Armor: {armorMultDelta} AP: {apDelta} Hit Count: {hitCountDelta}");
    }
}