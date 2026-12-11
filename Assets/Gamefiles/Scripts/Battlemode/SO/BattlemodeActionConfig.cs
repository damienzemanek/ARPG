using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;


[Serializable]
[CreateAssetMenu(fileName = "BattlemodeActionConfig", menuName = "ARPG/SO/BattlemodeActionConfig")]
public class BattlemodeActionConfig : ItemSO
{
    bool isEmptyRoleTarget => roleTarget == Role.EmptyTile;
    bool isIncreasingArmor => armorIncreasePercentage > 0;
    bool isMarkHitting => actionQualifier.HasFlag(ActionQualifier.MarkHit);
    
    public enum Role
    {
        None,
        Self, // GOAL
        Enemy,
        Ally, // GOAL
        Team, // GOAL
        EnemyTeam, // GOAL
        EmptyTile 
    }

    public enum ActionIdentifier
    {
        None,
        Move,
        Attack,
        AttackBuff,
        AttackDebuff,
        AttackMove,
        Heal,
        HealBuff,
        HealDebuff,
        HealMove,
        Buff,
        BuffMove,
        Debuff,
        DebuffMove,
        Armor,
        ArmorBuff,
        ArmorDebuff,
        ArmorMove,
    }

    public enum TargetingPattern
    {
        None,
        Self,
        Cross,
        Box,
    }

    [Flags]
    public enum BodyPart
    {
        None = 0,
        Head = 1 << 0,
        Body = 1 << 1,
        Legs = 1 << 2
    }

    [Serializable]
    public struct TargetingCfg
    {
        public TargetingPattern targetingPatternAdditive = TargetingPattern.None;
        [BoxGroup("Row Targeting")] public BattleTile.RowRank usableInRowRanks = BattleTile.RowRank.None;
        [BoxGroup("Row Targeting")] public BattleTile.RowRank targetRowRanks = BattleTile.RowRank.None;
        [BoxGroup("Row Targeting")] public bool targetCurrentRow = false;
        [BoxGroup("Col Targeting")] public BattleTile.ColRank usableInColRanks = BattleTile.ColRank.None;
        [BoxGroup("Col Targeting")] public BattleTile.ColRank targetColRanks = BattleTile.ColRank.None;
        [BoxGroup("Col Targeting")] public bool targetCurrentCol = false;
        public TargetingCfg() { }
    }

    public enum MovementDirection
    {
        None,
        Right,
        Left,
        Up,
        Down,
    }
    
    [Serializable]
    public struct MovementCfg
    {
        public MovementDirection direction;
        public int amount;
        public MovementCfg() { }
    }

    [Flags]
    public enum ActionQualifier
    {
        None = 0,
        Exhuast = 1 << 0,
        UnExhuastAll = 1 << 1,
        MarkHit = 1 << 2,
        ConsumeMark = 1 << 3,
    }
    
    [BoxGroup("Settings")] public string actionName { get => itemData.itemName; set => itemData.itemName = value; }
    [BoxGroup("Settings")] public int apCost = 1;
    [BoxGroup("Settings")] public Role roleTarget;
    [BoxGroup("Settings")] [ShowIf("isEmptyRoleTarget")] public bool moveToSelectedEmptyTile = false;
    [BoxGroup("Settings")] public ActionIdentifier actionIdentifier;
    [BoxGroup("Settings")] public ActionQualifier actionQualifier;
    [BoxGroup("Settings")] [ShowIf("isMarkHitting")] public List<BattleMutation> markStrategies;
    [BoxGroup("Settings")] public List<BattleMutation> battleMutations;
    [BoxGroup("Settings")] public BodyPart targetedBodyPart;
    [BoxGroup("Settings")] public bool useActionAnim = true;
    [BoxGroup("Settings")] public bool useActionDelays = true;
    [BoxGroup("Settings")] public int hitCount = 1; 
    [BoxGroup("Settings")] public int maxEocTargetingAttempts = 2; // STRETCH GOAL (I think this already works tho)
    
    
    
    [BoxGroup("Settings")] [InfoBox("This is the percentage of DMG of SELF to be inflicted on TARGET")] public int dmgMultiplier = 100;
    [BoxGroup("Settings")] [InfoBox("This is the percentage of max hp of TARGET to be healed")] public int healPercentage = 0;
    [BoxGroup("Settings")] [InfoBox("This is the percentage of armor to be generated")] public int armorIncreasePercentage = 0;
    
    [BoxGroup("Settings")] [InfoBox("This is the percentage of DMG of SELF to be inflicted on TARGET")] public int self_dmgMultiplier = 100;
    [BoxGroup("Settings")] [InfoBox("This is the percentage of max hp of TARGET to be healed")] public int self_healPercentage = 0;
    [BoxGroup("Settings")] [InfoBox("This is the percentage of armor to be generated")] public int self_armorIncreasePercentage = 0;
    
    [BoxGroup("Settings")] [ShowIf("isIncreasingArmor")] public bool capArmorIncrease;
    [BoxGroup("Cfgs")] public TargetingCfg targetingCfg;
    [BoxGroup("Cfgs")] public MovementCfg movementCfg;
    [BoxGroup("Cfgs")] public MovementCfg targetMovementCfg;

    
    [BoxGroup("Effects")] public List<BattlemodeEffectConfigInstance> effectsToApplyToTarget = new();
    [BoxGroup("Effects")] public List<BattlemodeEffectConfigInstance> effectsToApplyToSelf = new();
    
    public int aoe = 0; // STRETCH GOAL
    

    public BattlemodeActionCtx GenerateActionCtx(
        BattlemodeActionCtx.Status _status,
        BattlerOccupantCtx actingBatlerCtx,
        BattlerOccupantCtx targetBatlerCtx = null,
        int overideApCost = -1)
    {
        var ctx = new BattlemodeActionCtx
        {
            currentHitCount = 1,
            maxHitCount = this.hitCount,
            hitCountDelta = 0,
            dmg = actingBatlerCtx?.currentDMG ?? 0,
            heal = targetBatlerCtx?.maxHp ?? 0,
            armor = actingBatlerCtx?.maxArmor ?? 0,
            deltaDmgMultiplier = this.dmgMultiplier,
            deltaHealMultiplier = this.healPercentage,
            deltaArmorMultiplier = this.armorIncreasePercentage,
            selfDeltaArmorMultiplier =  self_armorIncreasePercentage,
            selfDeltaDmgMultiplier =  self_dmgMultiplier,
            selfDeltaHealMultiplier =  self_healPercentage,
            status = _status,
            cfg = this,
            movementCfgInstanced = this.movementCfg,
            isArmorPiercing = false,
            targetMovementCfgInstanced = this.targetMovementCfg,
            targetingCfgInstanced = this.targetingCfg,
            critChanceCalculatedAlready = false,
            brokenBodyPart = BattlemodeActionConfig.BodyPart.None,
            markStrategies = markStrategies,
            battleMutations = battleMutations,
        };

        if (actingBatlerCtx is CharacterOccupantCtx)
            ctx.ap = apCost;
        
        if(overideApCost != -1)
            ctx.ap = overideApCost;
        
        ctx.apDelta = 0;

        return ctx;
    }

    public enum RowColUsableTargetNum
    {
        UsableRow,
        UsableCol,
        TargetRow,
        TargetCol
    }
    
    public string GetColOrRow(RowColUsableTargetNum get)
    {
        switch (get)
        {
            case RowColUsableTargetNum.UsableRow:
            {
                var ranks = targetingCfg.usableInRowRanks;
                if (ranks == BattleTile.RowRank.None) return "";
                int min = ranks.HasFlag(BattleTile.RowRank.Top) ? 1 : ranks.HasFlag(BattleTile.RowRank.Middle) ? 2 : 3;
                int max = ranks.HasFlag(BattleTile.RowRank.Bottom) ? 3 : ranks.HasFlag(BattleTile.RowRank.Middle) ? 2 : 1;
                if(ranks.HasFlag(BattleTile.RowRank.Top) && ranks.HasFlag(BattleTile.RowRank.Bottom)) return "1,3";
                return min == max ? $"{min}" : $"{min}-{max}";
            }
            
            case RowColUsableTargetNum.TargetRow:
            {
                var ranks = targetingCfg.targetRowRanks;
                if(ranks == BattleTile.RowRank.None) return "";
                int min = ranks.HasFlag(BattleTile.RowRank.Top) ? 1 : ranks.HasFlag(BattleTile.RowRank.Middle) ? 2 : 3;
                int max = ranks.HasFlag(BattleTile.RowRank.Bottom) ? 3 : ranks.HasFlag(BattleTile.RowRank.Middle) ? 2 : 1;
                if(ranks.HasFlag(BattleTile.RowRank.Top) && ranks.HasFlag(BattleTile.RowRank.Bottom)) return "1,3";
                return min == max ? $"{min}" : $"{min}-{max}";
            }

            case RowColUsableTargetNum.UsableCol:
            {
                var ranks = targetingCfg.usableInColRanks;
                if(ranks == BattleTile.ColRank.None)  return "";
                bool center = ranks.HasFlag(BattleTile.ColRank.Center);

                int min = 4;
                int max = 0;

                if (ranks.HasFlag(BattleTile.ColRank.Left1) || ranks.HasFlag(BattleTile.ColRank.Right1))
                {
                    min = Mathf.Min(min, 1);
                    max = Mathf.Max(max, 1);
                }

                if (ranks.HasFlag(BattleTile.ColRank.Left2) || ranks.HasFlag(BattleTile.ColRank.Right2))
                {
                    min = Mathf.Min(min, 2);
                    max = Mathf.Max(max, 2);
                }

                if (ranks.HasFlag(BattleTile.ColRank.Left3) || ranks.HasFlag(BattleTile.ColRank.Right3))
                {
                    min = Mathf.Min(min, 3);
                    max = Mathf.Max(max, 3);
                }
                
                if(ranks.HasFlag(BattleTile.ColRank.Right1) && ranks.HasFlag(BattleTile.ColRank.Right3) && !ranks.HasFlag(BattleTile.ColRank.Right2)) return "1,3";
                if(ranks.HasFlag(BattleTile.ColRank.Left1) && ranks.HasFlag(BattleTile.ColRank.Left3) && !ranks.HasFlag(BattleTile.ColRank.Left2)) return "1,3";
                if(ranks.HasFlag(BattleTile.ColRank.Right2) && ranks.HasFlag(BattleTile.ColRank.Center) && !ranks.HasFlag(BattleTile.ColRank.Right1)) return "C,2";
                if(ranks.HasFlag(BattleTile.ColRank.Left2) && ranks.HasFlag(BattleTile.ColRank.Center) && !ranks.HasFlag(BattleTile.ColRank.Left1)) return "C,2";
                if(ranks.HasFlag(BattleTile.ColRank.Right3) && ranks.HasFlag(BattleTile.ColRank.Center) 
                    && !ranks.HasFlag(BattleTile.ColRank.Right1) && !ranks.HasFlag(BattleTile.ColRank.Right2)) return "C,3";
                if(ranks.HasFlag(BattleTile.ColRank.Left3) && ranks.HasFlag(BattleTile.ColRank.Center)
                    && !ranks.HasFlag(BattleTile.ColRank.Left1) && !ranks.HasFlag(BattleTile.ColRank.Left2)) return "C,3";

                if (center) return max == 0 ? "C" : $"C-{max}";
                return min == max ? $"{min}" : $"{min}-{max}";
            }
            case RowColUsableTargetNum.TargetCol:
            {
                var ranks = targetingCfg.targetColRanks;
                if(ranks == BattleTile.ColRank.None) return "";

                bool center = ranks.HasFlag(BattleTile.ColRank.Center);

                int min = 4;
                int max = 0;

                if (ranks.HasFlag(BattleTile.ColRank.Left1) || ranks.HasFlag(BattleTile.ColRank.Right1))
                {
                    min = Mathf.Min(min, 1);
                    max = Mathf.Max(max, 1);
                }

                if (ranks.HasFlag(BattleTile.ColRank.Left2) || ranks.HasFlag(BattleTile.ColRank.Right2))
                {
                    min = Mathf.Min(min, 2);
                    max = Mathf.Max(max, 2);
                }

                if (ranks.HasFlag(BattleTile.ColRank.Left3) || ranks.HasFlag(BattleTile.ColRank.Right3))
                {
                    min = Mathf.Min(min, 3);
                    max = Mathf.Max(max, 3);
                }
                
                if(ranks.HasFlag(BattleTile.ColRank.Right1) && ranks.HasFlag(BattleTile.ColRank.Right3)) return "1,3";
                if(ranks.HasFlag(BattleTile.ColRank.Left1) && ranks.HasFlag(BattleTile.ColRank.Left3)) return "1,3";
                if(ranks.HasFlag(BattleTile.ColRank.Right2) && ranks.HasFlag(BattleTile.ColRank.Center)) return "C,2";
                if(ranks.HasFlag(BattleTile.ColRank.Left2) && ranks.HasFlag(BattleTile.ColRank.Center)) return "C,2";
                if(ranks.HasFlag(BattleTile.ColRank.Right3) && ranks.HasFlag(BattleTile.ColRank.Center)) return "C,3";
                if(ranks.HasFlag(BattleTile.ColRank.Left3) && ranks.HasFlag(BattleTile.ColRank.Center)) return "C,3";

                if (center) return max == 0 ? "C" : $"C-{max}";
                return min == max ? $"{min}" : $"{min}-{max}";
            }

            default: return "";
        }
    }

    public List<string> GetSelfDetails()
    {
        var ret = new List<string>();
        
        if(self_dmgMultiplier > 0)
            ret.Add("DMG: " + self_dmgMultiplier);
        if(self_healPercentage > 0)
            ret.Add("HEAL: " + self_healPercentage);
        if(self_armorIncreasePercentage > 0)
            ret.Add("ARMOR: " + self_armorIncreasePercentage);
        
        if (movementCfg.amount > 0)
            ret.Add("Moves Self: " + movementCfg.direction.ToString().ToUpper() + " " + movementCfg.amount);
        
        foreach (var targEff in effectsToApplyToSelf)
            ret.Add(targEff.defaultEffectStrategyValues.GetEffectDetailText());
        
        return ret;
    }
    
    // Creates a list of targetting details
    public List<string> GetTargetDetails()
    {
        var ret = new List<string>();
        
        // DMG
        if(dmgMultiplier > 0) ret.Add($"DMG {dmgMultiplier}%");
        // HEAL 
        if(healPercentage  > 0) ret.Add($"HEAL {healPercentage}%");
        // ARMOR
        if(armorIncreasePercentage > 0) ret.Add($"ARMOR {armorIncreasePercentage}%");
        
        
        
        // Body Part
        if (targetedBodyPart != BodyPart.None)
        {
            var bodyParts = new List<string>();
            if (targetedBodyPart.HasFlag(BodyPart.Body)) bodyParts.Add("BODY");
            if (targetedBodyPart.HasFlag(BodyPart.Head)) bodyParts.Add("HEAD");
            if (targetedBodyPart.HasFlag(BodyPart.Legs)) bodyParts.Add("LEGS");
            ret.Add($"Hits: [ {string.Join(" , ", bodyParts)} ]");
        }
        
        // TARGET EFFECTS
        foreach (var targEff in effectsToApplyToTarget)
            ret.Add(targEff.defaultEffectStrategyValues.GetEffectDetailText());

        if (actionQualifier.HasFlag(ActionQualifier.MarkHit))
        {
            if (markStrategies == null || markStrategies.Count <= 0)
            {
                Debug.LogError("No Mark Strategies found on MarkHit Action Qualified Action, Must have at least 1 Mark Strategy");
                return ret;
            }
            
            foreach (var mark in markStrategies)
                ret.Add("On Mark Hit: " + mark.detail);
        }
        if(actionQualifier.HasFlag(ActionQualifier.ConsumeMark)) ret.Add("Consumes Mark");
        if(actionQualifier.HasFlag(ActionQualifier.Exhuast)) ret.Add("EXHAUST");
        if(actionQualifier.HasFlag(ActionQualifier.UnExhuastAll)) ret.Add("Un-Exhuasts All Exhuasted Actions");

        if (targetMovementCfg.amount > 0)
            ret.Add("Moves Target: " + movementCfg.direction.ToString().ToUpper() + " " + movementCfg.amount);
        
        return ret;
        // Self effects are different targeting detail prefab
    }
    
   // public override ItemSO ProvideItem(int _ = -1) => this;
}

public class BattlemodeActionCtx
{
    public enum Status
    {
        BeingHit,
        Acting,
        TurnEnd,
        BattleEnd,
        ExpeditionEnd,
    }
    
    public Status status;

    public int currentHitCount;
    public int maxHitCount;
    public int dmg;
    public int heal;
    public int armor;
    public int ap;

    public bool stunned;
    public int intentionsDelta;
    public int hitCountDelta;
    public int apDelta;
    public float deltaDmgMultiplier;
    public float deltaHealMultiplier;
    public float deltaArmorMultiplier;
    public float selfDeltaDmgMultiplier;
    public float selfDeltaHealMultiplier;
    public float selfDeltaArmorMultiplier;
    public bool hasCritChance;
    public bool critHit;
    public bool critChanceCalculatedAlready;
    public bool isBodyCompromisingAttack;
    public bool isArmorPiercing;

    public bool multiAttackAlreadyAnimated = false;
    public bool moves;
    public bool targetMoves;
    public BattleTracker.CalculatedMovement movement;
    public BattleTracker.CalculatedMovement targetMovement;

    public Vector3 finalPos;
    public Vector3 targetFinalPos;

    public bool retarget;
    public BattleTile targetedTile;
    public BattleTile actorTile;
    public bool bodyPartAlreadyBrokenThisAction => brokenBodyPart != BattlemodeActionConfig.BodyPart.None;
    public BattlemodeActionConfig.BodyPart brokenBodyPart;

    public BattlemodeActionConfig.TargetingCfg targetingCfgInstanced;
    public BattlemodeActionConfig.MovementCfg movementCfgInstanced;
    public BattlemodeActionConfig.MovementCfg targetMovementCfgInstanced;
    public BattlemodeActionConfig cfg;
    public List<BattleMutation> markStrategies;
    public List<BattleMutation> battleMutations;
    
    public List<BattlemodeEffectStrategyInstance> additionalEffectsToApplyToActor;
    public List<BattlemodeEffectStrategyInstance> additionalEffectsToApplyToTarget;
    
    public SpriteRenderer spriteRenderer;
    public SpriteRenderer idleSpriteRenderer;

    public void SetHealViaTargetMaxHealth(BattlerOccupantCtx targetBatlerCtx)
        => heal = targetBatlerCtx?.maxHp ?? 0;
    
    
}