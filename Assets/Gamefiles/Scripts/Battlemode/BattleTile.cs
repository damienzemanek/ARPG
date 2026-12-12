using System;
using System.Collections.Generic;
using System.Linq;
using EMILtools.Extensions;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using static BattlemodeActionConfig;
using static BattlerOccupantObject;


public class BattleTile : MonoBehaviour
{
    public Vector3 worldOccupantSpawnPos => transform.position + occupantSpawnOffset;
    public bool occupied => occupantCtx != null && occupantCtx.cfg != null;

    [Flags]
    public enum ColRank
    {
        None = 0,
        Left3 = 1 << 0,
        Left2 = 1 << 1,
        Left1 = 1 << 2,
        Center = 1 << 3,
        Right1 = 1 << 4,
        Right2 = 1 << 5,
        Right3 = 1 << 6,
    }
    
    [Flags]
    public enum RowRank
    {
        None = 0,
        Top = 1 << 0,
        Middle = 1 << 1,
        Bottom = 1 << 2,
    }
    
    
    [BoxGroup("Position")] [ReadOnly] public ColRank colRank;
    [BoxGroup("Position")] [ReadOnly] public RowRank rowRank;
    [BoxGroup("Position")] [ReadOnly] public int col, row;
    [BoxGroup("Position")] [ReadOnly] public GridWorld.BattlefieldSection section;
    
    [BoxGroup("Transient State")] [ReadOnly] public bool unselectable = false;
    [BoxGroup("Transient State")] [ReadOnly] public bool alreadySelected = false;
    [BoxGroup("Transient State")] [ReadOnly] bool isInRange = false;
    [BoxGroup("Transient State")] [ReadOnly] public bool tileCanBeSelectedOveride = false;
    [BoxGroup("Transient State")] [ShowInInspector] public OccupantCtx occupantCtx;
    
    [BoxGroup("Settings")] public Vector3 occupantSpawnOffset = new Vector3(3.5f, 0, -3.5f);

    [BoxGroup("References")] [Required] public GameObject display;
    [BoxGroup("References")] [Required] public GameObject display_AP;
    [BoxGroup("References")] [Required] public GameObject display_Armor;
    [BoxGroup("References")] [Required] public TextMeshPro lblTxt_ApOrIntention;
    [BoxGroup("References")] [Required] public TextMeshPro txt_AP;
    [BoxGroup("References")] [Required] public TextMeshPro txt_remainingHP;
    [BoxGroup("References")] [Required] public TextMeshPro txt_remainingArmor;

    [BoxGroup("References")] [Required] public Grid3D intentionsGrid;
    [BoxGroup("References")] [Required] public DetectorMouseClick mouseClickDetector;
    [BoxGroup("References")] [Required] public GameObject @default;
    [BoxGroup("References")] [Required] public GameObject contested;
    [BoxGroup("References")] [Required] public GameObject hover;
    [BoxGroup("References")] [Required] public GameObject selected;
    [BoxGroup("References")] [Required] public GameObject inRange;
    [BoxGroup("References")] [Required] public Alerter tileAlerter;
    [BoxGroup("References")] [Required] public SliderWorld hpSlider;

    
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_Move;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_Attack;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_AttackBuff;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_AttackDebuff;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_AttackMove;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_Heal;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_HealBuff;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_HealDebuff;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_HealMove;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_Buff;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_BuffMove;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_Debuff;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_DebuffMove;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_Armor;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_ArmorBuff;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_ArmorDebuff;
    [BoxGroup("References")] [Required] public Sprite actionIdentifier_ArmorMove;

    
    

    public void Init(int _col, int _row, OccupantCfg occupantCfg = null)
    {
        this.col = _col;
        this.row = _row;
        UnHover();

        if (occupantCfg == null)
        {
            Debug.Log("(EARLY RET) No occupent config given for BattleTile Init() at [" + col + ", " + row + "]");
            return;
        }

        switch (occupantCfg)
        {
            case CharacterConfig cc: occupantCtx = new CharacterOccupantCtx(cc); break;
            case EnemyConfig ec: occupantCtx = new EnemyOccupantCtx(ec); break;
            default: occupantCtx = new BattlerOccupantCtx(occupantCfg as BattlerConfig); break;
        }

        if (occupantCtx.cfg == null)
            Debug.LogError($"Created Occupant Ctx wrongly has null config [{occupantCtx.cfg}]");

        Spawn(occupantCfg);
        display_AP.SetActive(occupantCfg is BattlerConfig);
        var boo = occupantCtx.occObject.Get<BattlerOccupantObject>();
        boo.SetAllActionSpritesToFalse();
        boo.spriteRenderer.gameObject.SetActive(true);
        
    }

    public void GetSpriteRenderers(Sprite action,
        out SpriteRenderer idleSprRenderer, out SpriteRenderer actionSprRenderer)
    {
        idleSprRenderer = null;
        actionSprRenderer = null;
        if (action == null) return;
        if (occupantCtx == null) return;
        var boo = occupantCtx.occObject.Get<BattlerOccupantObject>();
        idleSprRenderer = boo.spriteRenderer;
        actionSprRenderer = boo.actionSprites[action];
    }

    public void Clear()
    {
        UnHover();
        unselectable = false;
        selected.SetActive(false);
        isInRange = false;
        inRange.SetActive(false);
        mouseClickDetector.detections.Clear();
        alreadySelected = false;
        tileCanBeSelectedOveride = false;
        display.SetActive(occupantCtx != null);
        occupantCtx?.occObject.Get<BattlerOccupantObject>().SetSpriteColor(SpriteColorType.Regular);
    }
    
    public void HideDisplay() => display.SetActive(false);
    
    public void HideAndMakeUnSelectable()
    {
        Clear();
        DefaultOrContestedSetActive(false);
        contested.SetActive(false);
        unselectable = true;
        occupantCtx?.occObject.Get<BattlerOccupantObject>().SetSpriteColor(SpriteColorType.Faded);
    }
    
    public void SetUnselectable(bool v) => unselectable = v;

    public void DefaultOrContestedSetActive(bool v)
    {
        if (section != GridWorld.BattlefieldSection.Contested)
        {
            @default.SetActive(v);
            contested.SetActive(false);
        }
        else
        {
            @default.SetActive(false);
            contested.SetActive(v);
        }
    }
    
    public void Unhide()
    {
        Clear();
        DefaultOrContestedSetActive(true);
    }

    public void Hover()
    {
        if (BattleTracker.Instance.currentTurn != BattleTracker.Turn.Player) return;
        if (!occupied && !tileCanBeSelectedOveride) return;
        if (unselectable) return;
        if (selected.activeInHierarchy) return;
        hover.SetActive(true);
        inRange.SetActive(false);
        Debug.Log("[BattleTile] Player Hovered over tile [" + col + ", " + row + "]");
    }
    

    public void UnHover()
    {
        hover.SetActive(false);
        if (isInRange)
        {
            inRange.SetActive(true);
            DefaultOrContestedSetActive(false);
        }
    }
    
    // Called from the event 
    public void Select()
    {
        Debug.Log("Selecting tile");
        if (BattleTracker.Instance.currentTurn == BattleTracker.Turn.Enemy) return;
        if (BattleTracker.Instance.currentTurn == BattleTracker.Turn.Transitioning) return;
        if (alreadySelected) return;
        if (!occupied && !tileCanBeSelectedOveride) return;
        if (unselectable) return;
        BattleTracker.Instance.SelectTile(this);
        Debug.Log("Selecting tile Successfull");
    }

    // Eventually called via BattlerTracker.Instance.SelectTile(this)
    public void SelectImplementation()
    {
        hover.SetActive(false);
        selected.SetActive(true);
        alreadySelected = true;
    }

    public void InRange()
    {
        Clear();
        DefaultOrContestedSetActive(false);
        isInRange = true;
        inRange.SetActive(true);
    }
    

    #region Display Stats

    public void UpdateTransientStats()
    {
        if (!occupied) return;
        if (occupantCtx is not BattlerOccupantCtx battlerCtx) return;
        SetHealth(battlerCtx.currentHp, battlerCtx.maxHp);
        SetArmor(battlerCtx.currentArmor);
        if (occupantCtx is not CharacterOccupantCtx characterCtx) return;
        SetAP(characterCtx.currentAP);
    }

    public void SetHealth(int current, float max)
    {
        var frac = max > 0 
            ? Mathf.Clamp01(current / max) 
            : 0;     
        txt_remainingHP.text = "" + current.ToString();
        hpSlider.SetSlider(frac);
        if (current > 0) return;
        txt_remainingHP.text = "0";
        TestKill();
    }

    public void SetArmor(int current)
    {
        if (current <= 0)
        {
            display_Armor.SetActive(false);
            txt_remainingArmor.text = "0";
            return;
        }
        display_Armor.SetActive(true);
        txt_remainingArmor.text = current.ToString();
    }

    public void SetAP(int current)
    {
        if (occupantCtx is not CharacterOccupantCtx characterCtx) return;
        txt_AP.text = current.ToString();
    }

    #endregion
    
    #region Intentons
    
    public void RegenerateAndDisplayGrid(int intentions)
    {
        if (intentions <= 0) { intentionsGrid.gameObject.SetActive(false); return; }
        intentionsGrid.gameObject.SetActive(true);
        if(intentions == intentionsGrid.x) return;
        intentionsGrid.x = intentions;
        Debug.Log($"{occupantCtx.cfg.name}'s tile: Set intentions amount to " + intentions);
    }
    
    public void DisplayIntentionToBattleTile(int intentionIndex, ActionIdentifier actionIdentifier, bool animateTween)
    {
        Debug.Log("[BattleTile: Opponent] Setting Intention: " + actionIdentifier + " at " + intentionIndex + " row size is [" + intentionsGrid.GetRow(0).rowPositions.Count + "]");
        var rowPos = intentionsGrid.GetRow(0).rowPositions;
        if (intentionIndex < 0 || intentionIndex >= rowPos.Count) return;
        var spriteRenderer = rowPos[intentionIndex].created.Get<SpriteRenderer>();
        var newSpr = actionIdentifier switch
        {
            ActionIdentifier.Move => actionIdentifier_Move,
            ActionIdentifier.Attack => actionIdentifier_Attack,
            ActionIdentifier.AttackBuff => actionIdentifier_AttackBuff,
            ActionIdentifier.AttackDebuff => actionIdentifier_AttackDebuff,
            ActionIdentifier.AttackMove => actionIdentifier_AttackMove,
            ActionIdentifier.Heal => actionIdentifier_Heal,
            ActionIdentifier.HealBuff => actionIdentifier_HealBuff,
            ActionIdentifier.HealDebuff => actionIdentifier_HealDebuff,
            ActionIdentifier.HealMove => actionIdentifier_HealMove,
            ActionIdentifier.Buff => actionIdentifier_Buff,
            ActionIdentifier.BuffMove => actionIdentifier_BuffMove,
            ActionIdentifier.Debuff => actionIdentifier_Debuff,
            ActionIdentifier.DebuffMove => actionIdentifier_DebuffMove,
            ActionIdentifier.Armor => actionIdentifier_Armor,
            ActionIdentifier.ArmorBuff => actionIdentifier_ArmorBuff,
            ActionIdentifier.ArmorDebuff => actionIdentifier_ArmorDebuff,
            ActionIdentifier.ArmorMove => actionIdentifier_ArmorMove,
            _ => throw new NotImplementedException("ActionIdentifier not implemented")
        };
        spriteRenderer.sprite = newSpr;
        if(animateTween) spriteRenderer.Get<WorldTweener>().PlaySequence(0.5f);
    }

    public void TryDisplayIntentions(bool tweenAnimate)
    {
        if (occupantCtx is not EnemyOccupantCtx eoc)
        {
            if (occupantCtx is CharacterOccupantCtx coc)
            {
                lblTxt_ApOrIntention.text = "CURRENT AP";
                txt_AP.text = coc.currentAP.ToString();
            }
            RegenerateAndDisplayGrid(0);
            return;
        }
        int amountOfActualActions = eoc.queuedActions.Count;
        RegenerateAndDisplayGrid(amountOfActualActions);
        lblTxt_ApOrIntention.text = "INTENTIONS";
        var intentionsAmount = (eoc.queuedActions.Count - eoc.currentIntentUsageCtx.removedIntentions);
        if (intentionsAmount < 0) intentionsAmount = 0;
        txt_AP.text = intentionsAmount.ToString();
        
        // For each intention
        for (int intentionsIndex = 0; intentionsIndex < amountOfActualActions; intentionsIndex++)
        {
            var actionIdentifier = eoc.queuedActions.ElementAt(intentionsIndex).actionCtx.cfg.actionIdentifier;
            DisplayIntentionToBattleTile(intentionsIndex, actionIdentifier, tweenAnimate);
        }
    }
    
    #endregion



    [Button]
    void Spawn(OccupantCfg config)
    {
        if (config is not BattlerConfig battlerConfig)
        {
            Debug.LogError("Trying to spawn a non-battler occupant");
            return;
        }

        occupantCtx.occObject = Instantiate(
            config.prefab, transform.position + occupantSpawnOffset, Quaternion.identity)
            .Get<OccupantObject>();
        occupantCtx.occObject.name = config.name;
        display.SetActive(true);
        UpdateTransientStats();
        Debug.Log("Spawned " + config.name + " at [" + col + ", " + row + "]");
    }
    

    public void ResetSpecialTargetConsiderations()
    {
        tileCanBeSelectedOveride = false;
    }

    public void SpecialTargetConsiderations(Role useTarget)
    {
        if (useTarget == Role.EmptyTile && IsEmptyTile())
        {
            unselectable = false;
            tileCanBeSelectedOveride = true;
        }
    }

    public bool IsEnemy() => occupantCtx?.cfg is EnemyConfig;
    public bool IsSelf(OccupantCfg selfConfig) => occupantCtx?.cfg == selfConfig;

    public bool IsAlly(OccupantCfg selfConfig)
    {
        bool ret = occupantCtx?.cfg is CharacterConfig && !IsSelf(selfConfig);
        Debug.Log($"[ALLY CHECK] on tile ({col}, {row}): is: {ret}");
        return ret;
    }
    public bool IsEmptyTile() => occupantCtx == null;

    public bool IsSameRoleTarget(Role roleTarget, OccupantCfg compareCfg)
    {
        switch (roleTarget)
        {
            case Role.Enemy: return IsEnemy();
            case Role.Self: return IsSelf(compareCfg);
            case Role.Ally: return IsAlly(compareCfg);
            case Role.EmptyTile: return IsEmptyTile();
            default: return false;
        }
    }

    [Button]
    public void TestKill()
    {
        ResetTileOccupancy(true);
    }

    public void ResetTileOccupancy(bool destroy)
    {
        display.SetActive(false);
        if (occupantCtx.occObject != null)
        {
            if (destroy && Application.isPlaying) Destroy(occupantCtx.occObject.gameObject);
            else if (destroy) DestroyImmediate(occupantCtx.occObject.gameObject);
        }
        occupantCtx = null;
        Debug.Assert(occupantCtx == null, "OccupantCtx should be null after destroying");
    }
    
    

    public void TransferInOccupant(BattleTile previousTile, GridWorld grid)
    {
        if (occupantCtx != null)
            { Debug.LogError("Trying to transfer occupant to a tile that already has an occupant"); return; }
        if (previousTile == null)
            { Debug.LogError("Previous tile is null"); return; }
        if(previousTile.occupantCtx == null)
            { Debug.LogError($"Previous tile [{previousTile.col} , {previousTile.row}] does not have an occupant"); return; }
        occupantCtx = previousTile.occupantCtx;
        occupantCtx.newTilePosition = this;
        previousTile.occupantCtx.occObject.transform.position = transform.position + occupantSpawnOffset;
        Clear();
        display.SetActive(true);
        previousTile.ResetTileOccupancy(false);
        grid.UpdateGrid();
        TryDisplayIntentions(false);
        if(occupantCtx != null && occupantCtx.cfg != null)
            Debug.Log($"Transferred occupant [{occupantCtx.cfg.occupantName}] from " + previousTile.col + ", " + previousTile.row + " to " + col + ", " + row);
    }
    
    public void SwapOccupants(BattleTile previousTile, GridWorld grid)
    {
        if (previousTile == null) { Debug.LogError("Trying to swap occupants with a null tile"); return; }
        if (occupantCtx == null) { Debug.LogError($"Tile [{col}, {row}] does not have an occupant to swap"); return; }
        if (previousTile.occupantCtx == null) { Debug.LogError($"Tile [{previousTile.col}, {previousTile.row}] does not have an occupant to swap"); return; }

        var previousOccupant = occupantCtx;
        var otherOccupant = previousTile.occupantCtx;

        occupantCtx = otherOccupant;
        previousTile.occupantCtx = previousOccupant;

        occupantCtx.newTilePosition = this;
        previousTile.occupantCtx.newTilePosition = previousTile;

        occupantCtx.occObject.transform.position = transform.position + occupantSpawnOffset;
        previousTile.occupantCtx.occObject.transform.position = previousTile.transform.position + previousTile.occupantSpawnOffset;
        
        Clear();
        previousTile.Clear();
        grid.UpdateGrid();
        
        previousTile.TryDisplayIntentions(false);
        TryDisplayIntentions(false);

        Debug.Log($"Swapped occupants between [{col}, {row}] and [{previousTile.col}, {previousTile.row}]");
    }
}
