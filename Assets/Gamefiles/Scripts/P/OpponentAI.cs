using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EMILtools.Extensions;
using Sirenix.OdinInspector;
using Unity.VisualScripting;
using UnityEngine;
using static BattleTracker;
using static GridWorld;
using Random = UnityEngine.Random;

public class OpponentAI : MonoBehaviour
{
    public class OrderCtx
    {
        public EnemyOccupantCtx eoc;
        public BattleTile myTile;
    }

    [ShowInInspector] public List<OrderCtx> battlerAttackOrder = new();
    
    public float proto_delayBetweenAttacks = 0.5f;
    public float proto_delayBetweenAttackers = 1f;
    public float proto_delayBetweenAttackFinishing = 0.15f;

    [Required] public BattlemodeActionConfig moveActionCfg;
    [Required] public BattlemodeActionConfig armorActionCfg;
    
    public void QueueOpponentActionsAtTurnStart(List<BattleTile> opponentTiles)
    {
        battlerAttackOrder.Clear();
        
        // Opponent's Attack Order
        foreach (var tile in opponentTiles)
            battlerAttackOrder.Add(new OrderCtx(){ myTile = tile, eoc = tile.occupantCtx as EnemyOccupantCtx});

        if (opponentTiles.Count == 0)
        {
            Debug.LogWarning("No Opponent Tiles Found");
            return;
        }
        
        // Sort the Order
        battlerAttackOrder.Sort((a, b) =>
        {
            EnemyConfig aConfig = (EnemyConfig)a.myTile.occupantCtx.cfg;
            EnemyConfig bConfig = (EnemyConfig)b.myTile.occupantCtx.cfg;

            return aConfig.attackOrder.CompareTo(bConfig.attackOrder);
        });
        
        // Queue Actions for each battler
        foreach (var orderCtx in battlerAttackOrder)
        {
            var eoc = orderCtx.eoc;
            orderCtx.eoc = eoc;

            // For each intention
            for (;eoc.queuedActions.Count < eoc.currentIntentUsageCtx.intentionsAmount;)
            {
                var newQueuedAction = GenerateOpponentQueuedAction(orderCtx, GetNewIntentsActionCfg(eoc));
                eoc.queuedActions.AddLast(newQueuedAction);
                Debug.Log("[OPP AI] Queued Intention : " + newQueuedAction.actionCtx.cfg.actionName);
            }
            
            orderCtx.myTile.TryDisplayIntentions(true);
        }
    }
//Intention Queue Now At: " + eoc.queuedActions.Count + " out of currentMaxIntentions: " + currentMaxIntentions

    public QueuedAction GenerateOpponentQueuedAction(OrderCtx orderCtx, BattlemodeActionConfig actionCfg)
    {
        if(orderCtx.eoc == null) { Debug.LogError("No Occupant Context found when queing action"); return null; }
        if (orderCtx.eoc is not EnemyOccupantCtx eoc)
            { Debug.LogError("No Enemy Occupant Context found when queing action"); return null; }
        
        // Generate Action Context
        var actionCtx = actionCfg.GenerateActionCtx(
            BattlemodeActionCtx.Status.Acting,
            eoc,
            null); //this null is a slot only for teamates and healing them
                
        // Create the action for queuing
        QueuedAction newQueuedAction = new QueuedAction();
        newQueuedAction.Init();
        newQueuedAction.actingOccupantCtx = eoc;
        newQueuedAction.actionCtx = actionCtx;
        newQueuedAction.lookingForTarget = actionCtx.cfg.roleTarget;
        newQueuedAction.actorTile = orderCtx.myTile;

        // Before Queued Resolves
        foreach (var effect in eoc.currentEffects)
            effect.ResolveEffectRightBeforeQueued(eoc, actionCtx);
        foreach(var spEffect in eoc.specialEffects)
            spEffect.ResolveEffectRightBeforeQueued(eoc, actionCtx);
        
        // Assign to order's queued action
        return newQueuedAction;
    }
    
    
    
    public BattlemodeActionConfig GetNewIntentsActionCfg(EnemyOccupantCtx eoc)
    {
        float hpPerc01 = eoc.currentHp / eoc.maxHp;
        var newIntentUsage = eoc.enemyCfg.intentUsageCfg.GetAndProgressIntent(hpPerc01, eoc.currentIntentUsageCtx, eoc.enemyCfg);
        
        // Acounting for saved intentions, saves will allways be an actual action
        var actionIndex = newIntentUsage.intentIndex;

        // Get the action via the intention index
        // if null keep looping for a bit
        var actionCfg = GetAnEquippedActionCfg(eoc, actionIndex);
        if(actionCfg == null)
        {
            int maxAttempts = eoc.enemyCfg.equippedActions.Length;
            for (int i = 0; i < maxAttempts; i++)
            {
                int index = (actionIndex + i) % maxAttempts;
                actionCfg = eoc.enemyCfg.equippedActions.GetValue(index) as BattlemodeActionConfig;
                if (actionCfg != null) break;
            }
        }
        return actionCfg;
    }
    
    BattleTile FindCurrentTile(GridWorld grid, EnemyOccupantCtx eoc)
    {
        grid.GetBattlerTiles(out var opponentTiles, out _);
        return opponentTiles.FirstOrDefault(t => t.occupantCtx == eoc);
    }
    
    public void AttackAll(GridWorld grid, Action onAttackComplete)
    {
        if(battlerAttackOrder == null || battlerAttackOrder.Count == 0) Debug.LogError("Opponent Attack Order is empty");
        else StartCoroutine(C_Proto_AttackAll(battlerAttackOrder, grid, onAttackComplete));
    }
    
    IEnumerator C_Proto_AttackAll(List<OrderCtx> attackOrder, GridWorld grid, Action onAttacksComplete)
    {
        foreach (var orderCtx in attackOrder)
        {
            // accounts for enemies that move or die
            orderCtx.myTile = FindCurrentTile(grid, orderCtx.eoc);
            if (orderCtx.myTile == null || orderCtx.myTile.occupantCtx == null)  // dead or moved
            {
                Debug.Log($"[OPP AI] Tile who previously had OccupantCtx has no OccupantCtx, skipping...");
                continue;
            }
            yield return StartCoroutine(C_OpponentUseAction(orderCtx, grid));
            
            Debug.Log($"{orderCtx.eoc.cfg.occupantName} finished all attacks");
            yield return new WaitForSeconds(proto_delayBetweenAttackers);
            orderCtx.eoc.currentIntentUsageCtx.removedIntentions = 0;
        }
        grid.UpdateGrid();
        Debug.Log("ALL ENEMIES DONE ATTACKING!");
        onAttacksComplete?.Invoke();
    }

    public enum AltAction
    {
        None,
        Move,
        Defend
    }
    
    public IEnumerator C_OpponentUseAction(OrderCtx _orderCtx, GridWorld grid)
    {
        _orderCtx.eoc.currentIntentUsageCtx.removedIntentions = 0; // resets to 0
        for (;_orderCtx.eoc.queuedActions.Count - _orderCtx.eoc.currentIntentUsageCtx.removedIntentions > 0;)
        {
            var eoc = _orderCtx.eoc;
            var _queuedAction = eoc.queuedActions.First();
            Debug.Log($"[OPP AI] Using First Action {_queuedAction.actionCtx.cfg.actionName}, sequence size is {eoc.queuedActions.Count}, sequnce is: ");
            eoc.queuedActions.ToList().PrintList();
            QueuedAction queuedAction = _queuedAction;               // prevents closure
            OrderCtx orderCtx = _orderCtx;                           // prevents closure
            
            // Refresh my tile if I moved
            RefreshTile();

            // action attempts max reached
            if (eoc.currentIntentUsageCtx.currentIntentionIndexCurrentAttempt > queuedAction.actionCtx.cfg.maxEocTargetingAttempts)
                { yield return MoveOntoTryingNextAction(); continue; }
            
            // Usable Range Check
            RoleTarget selectedTarget = null;
            bool usable = grid.IsActionUsable(queuedAction.actionCtx.targetingCfgInstanced, orderCtx.myTile);
            AltAction altAction = AltAction.None;
            if (!usable)
            {
                Debug.Log("[OPP AI] Unusable Attack");
                //Move & reqeue
                var usableTile = grid.GetClosestUsableTile(queuedAction.actionCtx.targetingCfgInstanced, (orderCtx.myTile.col, orderCtx.myTile.row));
                if (usableTile != null) Debug.Log("[OPP AI] Cloeset Usable tile: [" + usableTile.row +  "," + usableTile.col + "]");
                else Debug.Log("[OPP AI] No Cloeset Usable tile found! Queuing Defend");
                selectedTarget = QueueMoveTarget(eoc, usableTile, queuedAction, orderCtx, grid, out altAction) 
                                 ?? QueueDefendTarget(eoc, orderCtx, out altAction);
                queuedAction = eoc.queuedActions.First(); // grab new first
                Debug.Log("[OPP AI] Attempting to do alternative action: " + queuedAction.actionCtx.cfg.actionName);

                if (!eoc.hasFreeIntent)
                {
                    eoc.currentIntentUsageCtx.currentIntentionIndexCurrentAttempt++;
                    eoc.currentIntentUsageCtx.removedIntentions++;
                    Debug.Log($"[OPP AI] Alternative Action: Removed an intention (Free Move Already Used)");
                }
                else
                {
                    eoc.hasFreeIntent = false;
                    Debug.Log($"[OPP AI] Alternative Action: Free Move Used, no intention removed");
                }
            }
            else
                // Target Selection & Internal Range Check (Can target empty tiles for movement)
                selectedTarget = SelectATargetUsingQueuedAction(orderCtx, queuedAction, grid);
            
            // If no target at all was found (nothing in range in any action), and were not already defending or moving
            if (selectedTarget == null)
            { yield return MoveOntoTryingNextAction(); continue; }
            
            var actingOccupantCtx = queuedAction.actingOccupantCtx;
            var targetOccupantCtx = (BattlerOccupantCtx)queuedAction.actionCtx.targetedTile.occupantCtx; // can be null for empty tile
            
            eoc.PreResolveBeforeActingEffectsOpponent(queuedAction);
            CheckForIntentionsDelta();
            eoc.queuedActions.RemoveFirst();

            // stun happens here so resolves can still occur
            if (queuedAction.actionCtx.stunned)
            {
                yield return queuedAction.actorTile.tileAlerter.C_SendAlert("Stunned! Cannot act");
                continue;
            }
            
            yield return BattleTracker.Instance.C_UseAction(
                actingOccupantCtx,
                targetOccupantCtx, 
                selectedTarget,
                queuedAction,
                false);
            
            RefreshTile();
            CheckForIntentionsDelta();
            if(altAction == AltAction.None) orderCtx.myTile.TryDisplayIntentions(false); // needs to happen after rmeovefirst
            

            yield return new WaitForSeconds(proto_delayBetweenAttackFinishing + proto_delayBetweenAttacks);

            
            IEnumerator MoveOntoTryingNextAction()
            {
                eoc.currentIntentUsageCtx.currentIntentionIndexCurrentAttempt = 1; // resets to 1
                eoc.queuedActions.RemoveFirst();
                if (eoc.hasFreeRequeue) 
                //if the enemy cannot target anything at all, it has 1 free re-queue, if it hasn't already repostioned once
                {
                    eoc.hasFreeRequeue = false;
                    yield return queuedAction.actorTile.tileAlerter.C_SendAlert("Queueing Next Move, No Valid Targets");
                    QueueNewAction();
                    orderCtx.myTile.TryDisplayIntentions(true);
                    Debug.Log($"[OPP AI] Free Intent Used: Re-Queued A new move: {eoc.queuedActions.Last().actionCtx.cfg.actionName} for last action");
                }
                else
                {
                    Debug.Log("[OPP AI] Removed an Intentions on action: " + queuedAction.actionCtx.cfg.actionName);
                    orderCtx.eoc.currentIntentUsageCtx.removedIntentions++;
                    orderCtx.myTile.TryDisplayIntentions(true);
                    yield return queuedAction.actorTile.tileAlerter.C_SendAlert("Skipping Move, No Valid Targets");
                }
                Debug.Log("[OPP AI] Moving on from " + queuedAction.actionCtx.cfg.actionName + " to next action");
            }

            void RefreshTile()
            {
                var currentTile = eoc.newTilePosition != null
                    ? eoc.newTilePosition
                    : orderCtx.myTile;
                eoc.newTilePosition = null;
                orderCtx.myTile = currentTile;
                queuedAction.actorTile = currentTile;
            }

            void QueueNewAction()
            {
                var newQueuedAction = GenerateOpponentQueuedAction(orderCtx, GetNewIntentsActionCfg(eoc));
                eoc.queuedActions.AddLast(newQueuedAction);
            }

            void CheckForIntentionsDelta()
            {
                if (queuedAction.actionCtx.intentionsDelta == 0) return;
                if (queuedAction.actionCtx.intentionsDelta < 0)
                {
                    eoc.currentIntentUsageCtx.removedIntentions += queuedAction.actionCtx.intentionsDelta;
                    queuedAction.actionCtx.intentionsDelta = 0;
                    return;
                }
                
                for (int i = 0; i < queuedAction.actionCtx.intentionsDelta; i++)
                    QueueNewAction();

                queuedAction.actionCtx.intentionsDelta = 0; // changed from -- to set to 0, don't know why it was --, 
                // may have adverse consequences
            }
        }
    }
    

    RoleTarget QueueDefendTarget(EnemyOccupantCtx eoc, OrderCtx orderCtx, out AltAction altAction)
    {
        altAction = AltAction.Defend;
        Debug.Log("[OPP AI] Cannot Move, Queuing Defend Action");
        var newDefendActionCtx = GenerateOpponentQueuedAction(orderCtx, armorActionCfg);
        // Target: SELF for defending
        var targetTile = orderCtx.myTile;   
        newDefendActionCtx.actionCtx.targetedTile = targetTile;
        newDefendActionCtx.targSelfSlot.selfTile = targetTile;
        eoc.queuedActions.AddFirst(newDefendActionCtx);
        
        return newDefendActionCtx.targSelfSlot;
    }

    RoleTarget QueueMoveTarget(
        EnemyOccupantCtx eoc,
        BattleTile endTile,
        QueuedAction queuedAction,
        OrderCtx orderCtx,
        GridWorld grid, out AltAction altAction)
    {
        altAction = AltAction.None;
        var startTile = orderCtx.myTile;
        
        var newQueuedMoveAction = GenerateOpponentQueuedAction(orderCtx, moveActionCfg);
        // Target: FIRST tile of the shortest path. 
        var targetMoveTile = grid.GetNextMoveTile(startTile, endTile, 
            queuedAction.actionCtx.targetingCfgInstanced,
            true);
        if (targetMoveTile == null) return null;
        altAction = AltAction.Move;
        
        newQueuedMoveAction.actionCtx.targetedTile = targetMoveTile;
        newQueuedMoveAction.targEmptyTileSlot.emptyTile = targetMoveTile;
        eoc.queuedActions.AddFirst(newQueuedMoveAction);
        Debug.Log($"[OPP AI] Queued Move from [{orderCtx.myTile.col},{orderCtx.myTile.row}] "
                  + $"to [{targetMoveTile.col},{targetMoveTile.row}]");
        return newQueuedMoveAction.targEmptyTileSlot;
    }

    RoleTarget SelectATargetUsingQueuedAction(OrderCtx orderCtx,
        QueuedAction queuedAction,
        GridWorld grid)
    {
       grid.GetBattlerTiles(out _, out var playerTiles);
        
        // Target Selection
        switch (queuedAction.lookingForTarget)
        {
            case BattlemodeActionConfig.Role.Self:
                queuedAction.actionCtx.targetedTile = orderCtx.myTile; 
                queuedAction.targSelfSlot.selfTile = orderCtx.myTile;
                Debug.Log("[OPP AI] Self Target Selected : " + queuedAction.targSelfSlot.selfTile.occupantCtx.cfg.occupantName);
                return queuedAction.targSelfSlot;
            case BattlemodeActionConfig.Role.Ally:
                // queuedAction.targAlly.tile = actorTile; 
                // target = queuedAction.targAlly;
                break;
            case BattlemodeActionConfig.Role.Enemy:
                queuedAction.actionCtx.targetedTile = TryFindATarget();
                queuedAction.targEnemySlot.enemyTile = queuedAction.actionCtx.targetedTile;
                if(queuedAction.actionCtx.targetedTile != null) Debug.Log("[OPP AI] Tile to be attacked is :" + queuedAction.targEnemySlot.enemyTile.occupantCtx.cfg.occupantName + " at " + "position " + queuedAction.targEnemySlot.enemyTile.col + " , " +  queuedAction.targEnemySlot.enemyTile.row);
                else
                {
                    Debug.Log("[OPP AI] No Tile to be attacked found");
                    return null;
                }
                return queuedAction.targEnemySlot;
            case BattlemodeActionConfig.Role.Team:
                // queuedAction.targAllyTeam.tiles.Add(actorTile); 
                // target = queuedAction.targAllyTeam;
                break;
            case BattlemodeActionConfig.Role.EnemyTeam:
                // queuedAction.targEnemyTeam.tiles.Add(actorTile); 
                // target = queuedAction.targEnemyTeam;
                break;
            case BattlemodeActionConfig.Role.EmptyTile:
                // happens during range check
                queuedAction.actionCtx.targetedTile = null;
                return queuedAction.targEmptyTileSlot;
        }
        
        return null;
        
        BattleTile TryFindATarget()
        {
            var atkPriority = orderCtx.eoc.attackPriority.RandBagPull();
            BattleTile potentialPriotityTarget = atkPriority switch
            {
                EnemyConfig.AttackPriority.LowHP => FindLowestHealthCharacterTile(playerTiles),
                EnemyConfig.AttackPriority.HighHP => FindHighestHealthCharacterTile(playerTiles),
                _ => playerTiles.First(),
            };
            var isTargetInRange = grid.IsTargetTargettable(queuedAction.actionCtx.targetingCfgInstanced, orderCtx.myTile, potentialPriotityTarget);
            if (isTargetInRange)
            {
                Debug.Log("[OPP AI] Priority Target found and within range.");
                return potentialPriotityTarget;
            }
            foreach (var nextPotentialTarget in playerTiles)
            {
                var isNextTargetInRange = grid.IsTargetTargettable(queuedAction.actionCtx.targetingCfgInstanced, orderCtx.myTile, nextPotentialTarget);
                if (!isNextTargetInRange) continue;
                Debug.Log("[OPP AI] A Non-Priority Target found and within range: " + nextPotentialTarget.occupantCtx.cfg.name + ", Because priority Target untargetable, linearly searched for this target.");
                return nextPotentialTarget;
            }
            Debug.Log("[OPP AI] No Target At All Found in Range for Action: " + queuedAction.actionCtx.cfg.actionName);
            return null;
        }
    }


    

    

    BattlemodeActionConfig GetAnEquippedActionCfg(EnemyOccupantCtx eoc, int actionIndex)
    {
        BattlemodeActionConfig action = null;
        var equippedActions = eoc.enemyCfg.equippedActions;
        if (equippedActions == null || equippedActions.Length == 0)
        {
            Debug.LogError($"[OPP AI] No equipped actions found for {eoc.enemyCfg.name}.");
            return null;
        }
        
        if (actionIndex >= 0 && actionIndex < eoc.enemyCfg.equippedActions.Length)
            action = eoc.enemyCfg.equippedActions[actionIndex];

        if (action == null)
        {
            int maxAttempts = eoc.enemyCfg.equippedActions.Length * 2;

            for (int i = 0; i < maxAttempts; i++)
            {
                int index = (actionIndex + i) % eoc.enemyCfg.equippedActions.Length;
                action = eoc.enemyCfg.equippedActions.GetValue(index) as BattlemodeActionConfig;

                if (action != null) break;
            }
        }

        if (action == null) Debug.LogError($"[OPP AI] No equipped actions found for {eoc.enemyCfg.name}.");
        else Debug.Log("[OPP AI] Retrieved Action : " + action.actionName);
        return action;
    }
    

    BattleTile FindLowestHealthCharacterTile(List<BattleTile> occupiedBattlerTiles)
    {
        if (occupiedBattlerTiles.Count == 0)
            { Debug.Log("[OPP AI] No target tiles to select lowest health"); return null; }
        
        BattleTile lowestHealth = null;
        foreach (BattleTile compare in occupiedBattlerTiles)
        {
            if (compare == null) continue;
            if (lowestHealth == null) { lowestHealth = compare; continue; }
            if(((BattlerOccupantCtx)compare.occupantCtx).currentHp < ((BattlerOccupantCtx)lowestHealth.occupantCtx).currentHp)
                lowestHealth = compare;
        }
        Debug.Log("[OPP AI] Found Lowest Health: " + lowestHealth.occupantCtx.cfg.name);
        return lowestHealth;
    }

    BattleTile FindHighestHealthCharacterTile(List<BattleTile> occupiedBattlerTiles)
    {
        if (occupiedBattlerTiles.Count == 0) {
            Debug.Log("[OPP AI] No Target Tiles to select highest health"); return null; }

        BattleTile highestHealth = null;
        foreach (var compare in occupiedBattlerTiles)
        {
            if (compare == null) continue;
            if (highestHealth == null) { highestHealth = compare; continue; }

            var compareHp = ((BattlerOccupantCtx)compare.occupantCtx).currentHp;
            var highestHp = ((BattlerOccupantCtx)highestHealth.occupantCtx).currentHp;
            if (compareHp > highestHp || (compareHp == highestHp && Random.value < 0.5f))
                highestHealth = compare;
        }
        Debug.Log("[OPP AI] Found Highest Health: " + highestHealth.occupantCtx.cfg.name);
        return highestHealth;
    }
    
}
