using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using EMILtools.Extensions;
using NUnit.Framework;
using Sirenix.OdinInspector;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Serialization;
using static BattlemodeActionConfig;
using static GridWorld;

public class BattleTracker : DesignPatterns.CreationalPatterns.Singleton<BattleTracker>
{
    public enum Turn
    {
        Player,
        Enemy,
        Transitioning
    }
    
    public class QueuedAction
    {
        public bool hasQueuedAction;
        public BattlemodeActionCtx actionCtx;
        public BattlerOccupantCtx actingOccupantCtx;
        public BattleTile actorTile;
        public Role lookingForTarget;  
        
        public SelfRoleTarget targSelfSlot;
        public AllyRoleTarget targAllySlot;
        public EnemyRoleTarget targEnemySlot;
        public AllyTeamTarget targAllyTeamSlot;
        public EnemyTeamTarget targEnemyTeamSlot;
        public EmptyTileTarget targEmptyTileSlot;
        
        public void Init()
        {
            targSelfSlot = new();
            targAllySlot = new();
            targEnemySlot = new();
            targAllyTeamSlot = new();
            targEnemyTeamSlot = new();
            targEmptyTileSlot = new();
            hasQueuedAction = false;
            actionCtx = null;
            actingOccupantCtx = null;
            actorTile = null;
            lookingForTarget = Role.None;
        }
    }

    bool _hasQueuedAction => queuedPlayerAction.hasQueuedAction;
    
    [BoxGroup("Settings")] public FadeSettings usingActionFadeSettings;
    [BoxGroup("Settings")] public float usingActionFadeAlpha = 0.6f;
    [BoxGroup("Settings")] public string hitCamAnimName = "Hit";
    [BoxGroup("Settings")] public string hitEnemyCamAnimName = "HitRight";


    [BoxGroup("Dependencies")] [Required] public GameObject usingActionFadeTarg;
    [BoxGroup("Dependencies")] [Required] public GridWorld grid;
    [BoxGroup("Dependencies")] [Required] public BattlemodePlayerInstance player;
    [BoxGroup("Dependencies")] [Required] public BattlemodeActionsDisplay actionsDisplay;
    [BoxGroup("Dependencies")] [Required] public ActionUserViewer actionUserViewer;
    [BoxGroup("Dependencies")] [Required] public BattlemodeEndStateManagement endStateManagement;
    [BoxGroup("Dependencies")] [Required] public TurnDisplay turnDisplay;
    [BoxGroup("Dependencies")] [Required] public OpponentAI opponentAI;
    [BoxGroup("Dependencies")] [Required] public Animator camAnimator;
    
    [BoxGroup("ReadOnly")] public bool actionInProgress = false;
    [BoxGroup("ReadOnly")] [ReadOnly] public Turn currentTurn;
    [BoxGroup("ReadOnly")] [ReadOnly, ShowIf("_hasQueuedAction"), ShowInInspector] 
                            public QueuedAction queuedPlayerAction = new();
    [BoxGroup("ReadOnly")] [ReadOnly, ShowInInspector] BattleConfig currentBattleConfig 
        => SessionData.HasInstance && SessionData.Instance.currentBattleConfig != null 
        ? SessionData.Instance.currentBattleConfig 
        : null;

    protected override void Awake() { base.Awake(); InitializeBattle(); }

    void InitializeBattle()
    {
        player.ResetPos();
        grid.PopulateGrid(currentBattleConfig);
        grid.DesignateTileRanks();
        queuedPlayerAction.Init();
        actionsDisplay.ShowEndTurnBtn(false);
        StartCoroutine(C_StartBattle());
        FadeEX.ResetFade(usingActionFadeSettings, false, usingActionFadeTarg, 0);
    }
    
    
    public void SelectTile(BattleTile tile, bool backSelect = false)
    {
        if (actionInProgress) return;
        Debug.Log("Selected Tile: [" + tile.row + ", " + tile.col + "]");
       
        if (queuedPlayerAction.hasQueuedAction)
        {
            if (backSelect) SelectPreviousSelectedTile();
            else TryUseQueuedAction(queuedPlayerAction, tile);
            return;
        }

        SelectANewTile();

        // No Tile is currently selected, Selects a new tile
        void SelectANewTile() 
        {
            grid.UnSelectAll();
            queuedPlayerAction.actingOccupantCtx = null;
            if(tile.occupantCtx is BattlerOccupantCtx battlerOccupantCtx)
                queuedPlayerAction.actingOccupantCtx = battlerOccupantCtx;
            HideActionsUI();
            player.ZoomIntoTile(tile, 
                () => actionsDisplay.ShowDisplay(tile));
        }
        
        // Action is currently queued, Unqueues that action and selects the previously selected tile
        void SelectPreviousSelectedTile()
        {
            // Reselect Previous Tile (Queued State -> Zoom State)
            grid.UnSelectAll();
            ClearRoleTargets();
            player.ZoomIntoTile(queuedPlayerAction.actorTile, 
                () => actionsDisplay.ShowDisplay(queuedPlayerAction.actorTile));
            queuedPlayerAction.hasQueuedAction = false;
            queuedPlayerAction.actionCtx = null;
        }
    }
    
    // Action is currently queued, Uses the queued action on a newly selected target tile
    void TryUseQueuedAction(QueuedAction queuedAction, BattleTile targetTile)
    {
        if (queuedAction.actingOccupantCtx.exhuastedActionCfgs.Contains(queuedPlayerAction.actionCtx.cfg))
            Debug.Log("Action has been exhuasted.");
        else // Normal Select Target Tile
        {
            // actor tile already selected during Queue
            queuedPlayerAction.actionCtx.targetedTile = targetTile;
            StartCoroutine(C_PlayerUseActionOnTargetTile(queuedPlayerAction, queuedPlayerAction.lookingForTarget));
        }
    }
    

    // PreReqs
    // - Target
    // - TargetRole
    // - QueuedAction
    // - Doesnt need a range check due to selection restrictions
    public IEnumerator C_PlayerUseActionOnTargetTile(QueuedAction queuedAction, Role targetRole)
    {
        bool isEmptyTileTargeted = false;
        RoleTarget selectedTarget = null;
        BattleTile targetTile = queuedAction.actionCtx.targetedTile;
        
        switch (targetRole)
        {
            case Role.Self:
                queuedAction.targSelfSlot.selfTile = targetTile; 
                selectedTarget = queuedAction.targSelfSlot;
                break;
            case Role.Ally:
                queuedAction.targAllySlot.allyTile = targetTile; 
                selectedTarget = queuedAction.targAllySlot;
                break;
            case Role.Enemy:
                queuedAction.targEnemySlot.enemyTile = targetTile; 
                selectedTarget = queuedAction.targEnemySlot;
                break;
            // No Team Targetting just yet
            // case Role.Team:
            //     queuedAction.targAllyTeamSlot.allyTiles.Add(targetTile); 
            //     selectedTarget = queuedPlayerAction.targAllyTeamSlot;
            //     break;
            // case Role.EnemyTeam:
            //     queuedAction.targEnemyTeamSlot.enemyTiles.Add(targetTile); 
            //     selectedTarget = queuedPlayerAction.targEnemyTeamSlot;
            //     break;
            case Role.EmptyTile:
                queuedAction.targEmptyTileSlot.emptyTile = targetTile; 
                selectedTarget = queuedAction.targEmptyTileSlot;
                isEmptyTileTargeted = true;
                break;
        }
        
        BattlerOccupantCtx actingOccupantCtx = queuedAction.actingOccupantCtx;
        BattlerOccupantCtx targetOccupantCtx = !isEmptyTileTargeted ? queuedAction.actionCtx.targetedTile.occupantCtx as BattlerOccupantCtx : null;
        
        grid.HideAllDisplays();

        yield return C_UseAction(actingOccupantCtx, targetOccupantCtx, selectedTarget, queuedAction, true);
        
        grid.ClearAllTiles();

        queuedAction.hasQueuedAction = false;
        
        UnSelectAll();
    }

    public IEnumerator C_FadeInActionViewer(GameObject actor, GameObject target, bool leftIsActor)
    {
        yield return CoroutineRunner.Instance.RunAllMethodsAtOnce(
            FadeEX.C_FadeToAlphaValueOf(usingActionFadeSettings, usingActionFadeTarg, usingActionFadeAlpha),
            actionUserViewer.C_ZoomIn(actor, target, leftIsActor));
    }
    
    public IEnumerator C_FadeOutActionViewer(GameObject actor, GameObject target, Vector3 actorFinalPos, Vector3 targetFinalPos)
    {
        yield return CoroutineRunner.Instance.RunAllMethodsAtOnce(
            FadeEX.C_FadeToAlphaValueOf(usingActionFadeSettings, usingActionFadeTarg, 0f),
            actionUserViewer.C_ZoomOut(actor, actorFinalPos, target, targetFinalPos));
    }

    public IEnumerator C_UseAction(
        BattlerOccupantCtx boc,
        BattlerOccupantCtx targetOccupantCtx,
        RoleTarget selectedTarget,
        QueuedAction queuedAction, 
        bool leftIsActor)
    {
        actionInProgress = true;
        BattleTile actorTile = queuedAction.actorTile;
        BattleTile targetTile = queuedAction.actionCtx.targetedTile;
        bool actorIsPlayer = false;
        if (boc is CharacterOccupantCtx coc)
        {
            actorIsPlayer = true;
            bool free = false;
            if (queuedAction.actionCtx.cfg.actionName == "Move")
            {
                if (boc.hasFreeIntent)
                {
                    free = true;
                    boc.hasFreeIntent = false;
                }
            }
            if (!free) coc.currentAP -= actionsDisplay.GetCurrentlySelectedAPCost();
        }

        
        
        // Movement Animation Setup 
        BattlerConfig battlerCfg = boc.cfg as BattlerConfig;
        var specificCfg = battlerCfg?.GetSpecificActionCfg(queuedAction.actionCtx.cfg);

        queuedAction.actionCtx.movement = new();
        var preventedSelfMovementSection = queuedAction.actingOccupantCtx is CharacterOccupantCtx ? BattlefieldSection.Right :  BattlefieldSection.Left;
        queuedAction.actionCtx.moves = DoesPrepareMovement(queuedAction.actorTile, preventedSelfMovementSection, queuedAction.actionCtx.movementCfgInstanced, queuedAction.actionCtx.movement);
        queuedAction.actionCtx.finalPos = queuedAction.actingOccupantCtx.occObject.transform.position;
        if (queuedAction.actionCtx.moves) queuedAction.actionCtx.finalPos = queuedAction.actionCtx.movement.newPath[^1].tile.worldOccupantSpawnPos;
        

        // First Attack
        string targetName = targetOccupantCtx?.cfg.name ?? "Empty";
        Debug.Log("Actor: " + boc.occObject.name + ", Target: " + targetName);
        selectedTarget?.ActedUponBy(queuedAction, actorTile);
        
        // Actual hits (times) hit count
        for (int currentHitcount = 2; currentHitcount <= queuedAction.actionCtx.cfg.hitCount; currentHitcount++)
        {
            // TODO: delay to be dependant on a dict storing moveanims, which itself is stored on the battlerconfig
            queuedAction.actionCtx.currentHitCount = currentHitcount;

            yield return new WaitForSeconds(0.14f); // delay between attack counts
            selectedTarget?.ActedUponBy(queuedAction, actorTile);
        }
        
        // Hit Delay 
        if(queuedAction.actionCtx.cfg.useActionDelays)
            yield return new WaitForSeconds(1f); // finish attacking
        
        if(specificCfg != null && specificCfg.damagesTarg)
            targetOccupantCtx?.occObject.Get<VFXShower>().StopShowingHitVFX();

        
        // Post Movements
        if (queuedAction.actionCtx.moves)
        {
            HandleMovement(queuedAction.actionCtx.movementCfgInstanced, queuedAction.actionCtx.movement);
            queuedAction.actorTile = queuedAction.actionCtx.movement.newPath[^1].tile;

            if (ReferenceEquals(targetOccupantCtx, boc))
                queuedAction.actionCtx.targetedTile = queuedAction.actorTile;
        }
        

        if (queuedAction.actionCtx.targetMoves && !ReferenceEquals(targetOccupantCtx, boc))
        {
            HandleMovement(queuedAction.actionCtx.targetMovementCfgInstanced, queuedAction.actionCtx.targetMovement);
            queuedAction.actionCtx.targetedTile = queuedAction.actionCtx.targetMovement.newPath[^1].tile;
        }
        
        

        if (queuedAction.actionCtx.cfg.useActionAnim)
        {
            Debug.Log(
                $"Actor Tile: {queuedAction.actorTile}, " +
                $"Actor Occupant: {queuedAction.actorTile?.occupantCtx}, " +
                $"Actor Object: {queuedAction.actorTile?.occupantCtx?.occObject}, " +
                $"Target Tile: {queuedAction.actionCtx.targetedTile}, " +
                $"Target Occupant: {queuedAction.actionCtx.targetedTile?.occupantCtx}, " +
                $"Target Object: {queuedAction.actionCtx.targetedTile?.occupantCtx?.occObject}"
            );
            
            GameObject actorObject = boc.occObject.gameObject;
            GameObject targetObject = targetOccupantCtx?.occObject?.gameObject;
            
            yield return C_FadeOutActionViewer(
                actorObject,
                targetObject,
                queuedAction.actionCtx.finalPos,
                queuedAction.actionCtx.targetFinalPos);
            
            queuedAction.actionCtx.idleSpriteRenderer?.gameObject.SetActive(true);
            queuedAction.actionCtx.spriteRenderer?.gameObject.SetActive(false);
        }

        // delay for status effects to resolve, eventually also for status add anims
        if(queuedAction.actionCtx.cfg.useActionDelays)
            yield return new WaitForSeconds(0.1f);
        
        // Actor After-Acting Resolves
        Debug.Log("Resolving After Acting: Actor");
        
        // Addition Effects
        // Note: Target is included here cause AfterEffect Resolves can still add to the AdditionalEffects
        //       lists of both Target and Actor
        boc.ActorResolveAfterActingEffects(queuedAction.actionCtx);
        boc.ActorAddEffectsAfterActing(queuedAction);
        
        boc.ActorAddAdditionalEffects(queuedAction, queuedAction.actionCtx);
        targetOccupantCtx?.TargetAddAdditionalEffects(queuedAction.actionCtx);
        
        grid.UpdateGrid(); // Updates AP and HP through transient stats
        actionInProgress = false;

        // TODO:
        // Check for win or lose
        // Load Exploration scene,
        // w/: saved location, rewards
    }
    
    

    
    public record struct MovementPathPoint
    {
        public BattleTile tile;
        public OccupantCtx occupantCtx;
    }

    public class CalculatedMovement
    {
        public List<MovementPathPoint> savePath;
        public MovementPathPoint[] newPath;
        public BattleTile originTile;
        public int actualAmount;
        public TileDirection dir;
    }
    
    public bool DoesPrepareMovement(BattleTile forTile, BattlefieldSection preventMovementIntoSection, MovementCfg move, CalculatedMovement calcMovement)
    {
        if (move.direction == MovementDirection.None) return false;
        if (move.amount <= 0) return false;
        Debug.Log($"[MOVE] Preparing movement {move.direction} amount:  {move.amount}");
        calcMovement.dir = move switch
        {
            _ when move.direction == MovementDirection.Right => TileDirection.Right,
            _ when move.direction == MovementDirection.Left => TileDirection.Left,
            _ when move.direction == MovementDirection.Up => TileDirection.Up,
            _ when move.direction == MovementDirection.Down => TileDirection.Down,
            _ => TileDirection.DiagDownLeft
        };
        

        calcMovement.originTile = forTile;
        if (calcMovement.originTile.occupantCtx == null) { Debug.LogError("Origin tile occupant is null"); return false; }
 
        // Distance 1: normal move or direct swap.
        if (move.amount == 1)
        {
            var destinationTile = grid.GetTileToThe(calcMovement.dir, forTile.row, forTile.col);
            if (destinationTile == null) { Debug.Log("[MOVE] Destination Tile Null"); return false;}
            if (destinationTile.section == preventMovementIntoSection) { Debug.Log("[MOVE] Cannot Move into section: " + preventMovementIntoSection); return false;}
            if (preventMovementIntoSection == BattlefieldSection.Left && destinationTile.section == BattlefieldSection.Contested) { Debug.Log("[MOVE] Cannot Move into section: " + BattlefieldSection.Contested); return false;}
            calcMovement.newPath = new[]
            {
                new MovementPathPoint { tile = destinationTile, occupantCtx = calcMovement.originTile.occupantCtx }
            };
            return true;
        }


        calcMovement.savePath = new List<MovementPathPoint>();

        // Snapshot the entire path BEFORE modifying any tiles.
        for (int i = 0; i <= move.amount; i++)
        {
            var tile = grid.GetTileToThe(calcMovement.dir, forTile.row, forTile.col, i);

            if (tile == null) break;
            if (tile.section == preventMovementIntoSection) break;
            if (preventMovementIntoSection == BattlefieldSection.Left && tile.section == BattlefieldSection.Contested) break;
            
            calcMovement.savePath.Add(new MovementPathPoint
            {
                tile = tile,
                occupantCtx = tile.occupantCtx
            });
        }

        calcMovement.actualAmount = calcMovement.savePath.IndexOf(calcMovement.savePath[^1]);
        
        int a = 1;
        foreach (var p in calcMovement.savePath)
        {
            Debug.Log($"SavePath Tile {a}: [" + p.tile.row + ", " + p.tile.col + "] " + (p.occupantCtx != null ? p.occupantCtx.cfg.name : "Empty"));
            a++;
        }
        
        // Build the final arrangement.
        calcMovement.newPath = new MovementPathPoint[calcMovement.actualAmount + 1];
        
        // Mover goes into the destination.
        calcMovement.newPath[^1] = new MovementPathPoint
        {
            tile = calcMovement.savePath[calcMovement.actualAmount].tile,
            occupantCtx = calcMovement.originTile.occupantCtx
        };
        
        return true;
    }
    
    void HandleMovement(MovementCfg move, CalculatedMovement calcMovement)
    {
        if (move.direction == MovementDirection.None) return;
        if (move.amount <= 0) return;
        if (calcMovement.originTile.occupantCtx == null) return;
        
        if (move.amount == 1)
        {
            var destinationTile = calcMovement.newPath[^1].tile;
            if (destinationTile.occupantCtx != null) destinationTile.SwapOccupants(calcMovement.originTile, grid);
            else destinationTile.TransferInOccupant(calcMovement.originTile, grid);
            return;
        }
        
        // Destination is empty: ordinary movement.
        if (calcMovement.savePath[^1].occupantCtx == null)
        {
            calcMovement.savePath[^1].tile.TransferInOccupant(calcMovement.originTile, grid);
            return;
        }
        
        // Existing occupants get compressed toward the origin.
        int newIndex = calcMovement.actualAmount -1;

        for (int i = calcMovement.actualAmount; i > 0; i--)
        {
            var occupant = calcMovement.savePath[i].occupantCtx;

            if (occupant == null)
                continue;

            calcMovement.newPath[newIndex] = new MovementPathPoint
            {
                tile = calcMovement.savePath[newIndex].tile,
                occupantCtx = occupant
            };

            newIndex--;
        }

        // Clear all affected tiles AFTER the snapshot/final arrangement is built.
        foreach (var point in calcMovement.savePath)
        {
            point.tile.Clear();
            point.tile.occupantCtx = null;
        }

        // Apply final arrangement.
        foreach (var point in calcMovement.newPath)
        {
            if (point.occupantCtx == null)
                continue;

            point.tile.occupantCtx = point.occupantCtx;
            point.occupantCtx.newTilePosition = point.tile;
            point.occupantCtx.occObject.transform.position =
                point.tile.transform.position + point.tile.occupantSpawnOffset;

            point.tile.display.SetActive(true);
        }

        grid.UpdateGrid();

        foreach (var point in calcMovement.savePath)
            point.tile.TryDisplayIntentions(false);
    }
        
    public void UnSelectAll()
    {
        Debug.Log("Unselecting all tiles and clearing role targets.");
        queuedPlayerAction.actingOccupantCtx = null;
        grid.UnSelectAll();
        HideActionsUI();
        ClearRoleTargets();
    }
    
    public void QueuePlayerAction(BattleTile tile, BattlemodeActionCtx actionCtx)
    {
        Debug.Log("[BattleTracker] Queueing action");
        if (tile.occupantCtx is CharacterOccupantCtx actingCharacterCtx)
        {
            Debug.Log("[BattleTracker] Checking AP : " + actingCharacterCtx.currentAP + " vs " + (actionCtx.ap + actionCtx.apDelta) + "");
            if (actingCharacterCtx.currentAP < (actionCtx.ap + actionCtx.apDelta)) return;
        }
        
        
        ClearRoleTargets();
        queuedPlayerAction.hasQueuedAction = true;
        queuedPlayerAction.actionCtx = actionCtx;
        queuedPlayerAction.actorTile = tile;
        queuedPlayerAction.lookingForTarget = actionCtx.cfg.roleTarget;
        Debug.Log("Queued action: " + actionCtx.cfg.name + " on tile: [" + tile.row + ", " + tile.col + "]");
        
        foreach(var effect in queuedPlayerAction.actingOccupantCtx.currentEffects)
            effect.ResolveEffectRightBeforeQueued(queuedPlayerAction.actingOccupantCtx, queuedPlayerAction.actionCtx);
        foreach(var spEffect in queuedPlayerAction.actingOccupantCtx.specialEffects)
            spEffect.ResolveEffectRightBeforeQueued(queuedPlayerAction.actingOccupantCtx, queuedPlayerAction.actionCtx);
        
        var inRangeTiles = grid.GetInRangeTiles(actionCtx, tile);
        
        if (actionCtx.cfg.roleTarget == Role.Ally || actionCtx.cfg.roleTarget == Role.Self)
            inRangeTiles = grid.ExcludeSection(BattlefieldSection.Right, inRangeTiles);
        else if(actionCtx.cfg.roleTarget == Role.Enemy)
            inRangeTiles = grid.ExcludeSection(BattlefieldSection.Left, inRangeTiles);

        Debug.Log(string.Join(", ", inRangeTiles.Select(t => $"[{t.row}, {t.col}]")));

        foreach (var t in inRangeTiles)
            t.InRange();
        
        var targetTiles = grid.GetAvaliableTargetTiles(
            myTarget: queuedPlayerAction.lookingForTarget,
            inRangeTiles,
            myTile: tile);
        
        
        player.ZoomOutToSelectQueuedAction();
        actionsDisplay.HideDisplay();
        

        foreach (var t in targetTiles)
        {
            t.SetUnselectable(false);
            t.ResetSpecialTargetConsiderations();
            t.SpecialTargetConsiderations(queuedPlayerAction.lookingForTarget);
        }
    }
    
    public bool GetUsableTiles(BattlemodeActionCtx actionCtx, BattleTile actingTile, out List<BattleTile> usableTiles)
    {
        usableTiles = new List<BattleTile>();
        foreach (var t in grid.GetAllTiles())
        {
            bool matchingRow = actionCtx.targetingCfgInstanced.usableInRowRanks.HasFlag(t.rowRank);
            bool matchingCol = actionCtx.targetingCfgInstanced.usableInColRanks.HasFlag(t.colRank);
            if (matchingRow || matchingCol) usableTiles.Add(t);
        }
        Debug.Log("[Grid] GetUsableTiles() Found: " + string.Join(", ", usableTiles.Select(t => $"[{t.row}, {t.col}]")));
        return usableTiles.Count > 0;
    }

    public bool IsInUsableTile(BattlemodeActionCtx actionCtx, BattleTile actingTile)
    {
        Debug.Log("Actionctx: " + actionCtx);
        if(actionCtx.targetingCfgInstanced.usableInColRanks.HasFlag(actingTile.colRank)) return true;
        if(actionCtx.targetingCfgInstanced.usableInRowRanks.HasFlag(actingTile.rowRank)) return true;
        if(actionCtx.targetingCfgInstanced.targetingPatternAdditive == TargetingPattern.Self) return true;
        return false;
    }

    public bool IsInTargettableRange(BattlemodeActionCtx actionCtx, BattleTile actingTile, out List<BattleTile> allInRangeTiles)
    {
        allInRangeTiles = grid.GetInRangeTiles(actionCtx, actingTile, false);
        if (allInRangeTiles.Count <= 0)
        {
            Debug.Log("[BattleTracker] Action {actionCtx.cfg.name} is not in range of any tiles.");
            return false;
        }
        bool canTargetSelf = actionCtx.cfg.roleTarget == Role.Self && allInRangeTiles.Any(t => t == actingTile);
        bool canTargetEnemy = actionCtx.cfg.roleTarget == Role.Enemy && allInRangeTiles.Any(t => t.occupantCtx is EnemyOccupantCtx);
        bool canTargetEmptyTile = actionCtx.cfg.roleTarget == Role.EmptyTile && allInRangeTiles.Any(t => t.occupantCtx == null);
        bool canTargetAlly = actionCtx.cfg.roleTarget == Role.Ally && allInRangeTiles.Any(t => t.occupantCtx is CharacterOccupantCtx);
        bool ret = canTargetSelf || canTargetEnemy || canTargetEmptyTile || canTargetAlly;
        Debug.Log($"[BattleTracker] Action {actionCtx.cfg.name} is in range of {allInRangeTiles.Count} total tiles, Can Role Target at least 1? {ret}");;
        return ret;
    }


    public void ClearRoleTargets()
    {
        queuedPlayerAction.targSelfSlot.ClearTarget();
        queuedPlayerAction.targAllySlot.ClearTarget();
        queuedPlayerAction.targEnemySlot.ClearTarget();
        queuedPlayerAction.targAllyTeamSlot.ClearTarget();
        queuedPlayerAction.targEnemyTeamSlot.ClearTarget();
        queuedPlayerAction.targEmptyTileSlot.ClearTarget();
        Debug.Log("Cleared role targets");
    }
    

    public void HideActionsUI()
    {
        actionsDisplay.HideDisplay();
        actionsDisplay.ShowEndTurnBtn(true);
    }

    void Won()
    {
        Debug.Log("All Enemies are dead or out of battle.");
        endStateManagement.EndStateWith(BattlemodeEndStateManagement.EndStates.Win); 
        actionsDisplay.endTurnBtn.SetActive(false);
        actionsDisplay.GUI.SetActive(false);
    }

    public void Lose()
    {
        Debug.Log("Player has lost.");
        endStateManagement.EndStateWith(BattlemodeEndStateManagement.EndStates.Lose);
        actionsDisplay.endTurnBtn.SetActive(false);
        actionsDisplay.GUI.SetActive(false);
    }
    
    public void StartPlayerTurn(bool firstTurn = false) 
    {
        grid.GetBattlerTiles(out var opponentTiles, out var playerTiles);

        Debug.Log("Ended enemy turn, Starting player Turn");
            
        Debug.Log("[BattleTracker] Resolving Start of Turn effects for player.");
        // Resolve End of Turn effects for player
        foreach (var plTile in playerTiles)
        {
            if (plTile.occupantCtx is not CharacterOccupantCtx coc) continue;
            coc.ResolveAfterTurnStartsEffects(plTile);
            Debug.Log("[BattleTracker] Resolved Start of Turn Effect for character occupant:" + coc.cfg.name);
        }
        
        grid.UpdateGrid();
        currentTurn = Turn.Player;
        if (IsBattleOver()) return;
        
        opponentTiles.ForEach(t =>
        {
            if (t.occupantCtx is not BattlerOccupantCtx boc) return;
            boc.hasFreeIntent = true;
            boc.hasFreeRequeue = true;
        });
        playerTiles.ForEach(t =>
        {
            if (t.occupantCtx is BattlerOccupantCtx boc)
                boc.hasFreeIntent = true;
        });
        if(opponentTiles.Count > 0) opponentAI.QueueOpponentActionsAtTurnStart(opponentTiles);
        
        actionsDisplay.ShowEndTurnBtn(true);

        if (!firstTurn)
        {
            foreach (var opponentTile in opponentTiles)
            {
                if (opponentTile.occupantCtx is not EnemyOccupantCtx enemyOccupantCtx) continue;
                enemyOccupantCtx.ResolveStartOfBattleOpponentEffects(enemyOccupantCtx.queuedActions);
            }
            
            foreach (var playerTile in playerTiles)
            {
                if (playerTile.occupantCtx is not CharacterOccupantCtx characterOccupantCtx) continue;
                characterOccupantCtx.ResolveStartOfBattlePlayerEffects(actionsDisplay.actionSlots);
            }
        }
    }

    public void EndPlayerTurn()
    {
        grid.GetBattlerTiles(out var opponentTiles, out var playerTiles);
        
        StartCoroutine(C_EndPlayerTurn());
        IEnumerator C_EndPlayerTurn()
        {
            Debug.Log("[BattleTracker] Resolving End of Turn effects for players.");
            foreach (var plrTile in playerTiles)
            {
                if (plrTile.occupantCtx is not CharacterOccupantCtx characterOccupantCtx) continue;
                characterOccupantCtx.ResolveAfterTurnEndsEffects(plrTile);
                Debug.Log("[BattleTracker] Resolved End of Turn Effect for character occupant:" + characterOccupantCtx.cfg.name);
            }
            
            grid.UpdateGrid();
            if (IsBattleOver()) yield break;
            
            //if (currentTurn == Turn.Transitioning) yield break; // idk if this neccesary
            
            actionsDisplay.ShowEndTurnBtn(false);
            turnDisplay.StartTurn(Turn.Enemy, StartEnemyTurnImplementation);
        }
        
        void StartEnemyTurnImplementation()
        {
            Debug.Log("Ended player turn, Starting Opponent Turn");
            
            Debug.Log("[BattleTracker] Resolving Start of Turn effects for opponents.");
            // Resolve End of Turn effects for player
            foreach (var opTile in opponentTiles)
            {
                if (opTile.occupantCtx is not EnemyOccupantCtx eoc) continue;
                eoc.ResolveAfterTurnStartsEffects(opTile);
                Debug.Log("[BattleTracker] Resolved Start of Turn Effect for enemy occupant:" + eoc.cfg.name);
            }
            
            currentTurn = Turn.Enemy;
            actionsDisplay.HideDisplay();
            actionsDisplay.ShowEndTurnBtn(false);
            grid.UpdateGrid();
            
            opponentAI.AttackAll(grid, EndEnemyTurn);
        }
    }

    public IEnumerator C_StartBattle()
    {
        player.ResetPos();
        yield return turnDisplay.StartBattle();
        player.ResetPos();
        turnDisplay.StartTurn(Turn.Player, () => StartPlayerTurn(true));

    }

    public void EndEnemyTurn()
    {
        StartCoroutine(C_EndEnemyTurn());
        IEnumerator C_EndEnemyTurn()
        {
            grid.GetBattlerTiles(out var opponentTiles, out _);
            Debug.Log("[BattleTracker] Resolving End of Turn effects for opponents.");
            // Resolve end of turn effects for opponents
            foreach (var oppTile in opponentTiles)
            {
                if (oppTile.occupantCtx is not EnemyOccupantCtx enemyOccupantCtx) continue;
                enemyOccupantCtx.ResolveAfterTurnEndsEffects(oppTile);
                Debug.Log("[BattleTracker] Resolved End of Turn Effect for enemy occupant:" + enemyOccupantCtx.cfg.name);
            }
            
            grid.UpdateGrid();
            yield return new WaitForSeconds(1f); // delay for after turn effects
            //if (currentTurn == Turn.Transitioning) yield break; // idk if this neccesary
            if (IsBattleOver()) yield break;
            
            grid.RefreshAllApsAndIntentions();
            grid.UpdateGrid();
            
            Debug.Log("Refresh Complete");
            
            turnDisplay.StartTurn(Turn.Player, () => StartPlayerTurn(false));
        }
    }

    bool IsBattleOver()
    {
        grid.GetBattlerTiles(out var enemyTiles, out var playerTiles);
        if(playerTiles.Count <= 0)
        {
            Lose();
            return true;
        }
        if(enemyTiles.Count <= 0)
        {
            Won();
            return true;
        }
        return false;
    }
    


    [Button]
    public void PlayHitAnim(bool playerAttacker)
    {
        camAnimator.Play(playerAttacker ? hitCamAnimName : hitEnemyCamAnimName);
    }
    
}
