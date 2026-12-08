using System;
using EMILtools.Extensions;
using ProArchitecture.Data;
using ProArchitecture.Logic;
using ProArchitecture.Predicates;
using ProSM;
using UnityEngine;
using static InteractableVisual;
using static InteractableVisual.InteractionVisualState;

public interface IRePollable { void RePoll(); }

public class InteractableVisual : MonoBehaviour, IRePollable
{
    public enum InteractionVisualState
    {
        None,
        Hoverable,
        Clickable,
    }

    [Serializable]
    public struct InteractionVisualCtx
    {
        public int hoverIndex;
        public int clickableIndex;
        public BlittableReference<Interactable> interactable;
        public BlittableReference<MaterialAlteration> matAlter;
    }
    
    public Interactable interactable;
    public MaterialAlteration matAlter;
    public ProSM<InteractionVisualCtx> sm;
    public InteractionVisualCtx data;
    

    protected void Awake()
    {
        sm.Initialize(1);
        sm.InitLayer(0, None);
        
        sm.AddAnyTransition(0, Hoverable, InteractionVisualPredicates.IsHoverable);
        sm.AddAnyTransition(0, Clickable, InteractionVisualPredicates.IsClickable);
        sm.AddAnyTransition(0, None, InteractionVisualPredicates.IsNone);
        data.matAlter = BlittableReference<MaterialAlteration>.Allocate(matAlter);
        data.interactable = BlittableReference<Interactable>.Allocate(interactable);

        sm.layers[0].states[(int)None].OnEnterState = InteractionVisualOperations.DoNoneOpLogic;
        sm.layers[0].states[(int)Hoverable].OnEnterState = InteractionVisualOperations.DoHoverableOpLogic;
        sm.layers[0].states[(int)Clickable].OnEnterState = InteractionVisualOperations.DoClickableOpLogic;
    }

    void Start() => sm.Entry(ref data);

    public void RePoll() => sm.TryPollTransitions(ref data);

}

public static unsafe class InteractionVisualOperations
{
    public static Operation<InteractionVisualCtx> DoNoneOp = new(&DoNone);
    public static Logic<InteractionVisualCtx> DoNoneOpLogic = LogicBuilder<InteractionVisualCtx>.Static.Add(DoNoneOp).Build();
    static void DoNone(InteractionVisualCtx* ctx)
    {
        ref InteractionVisualCtx _ctx = ref PtrEX.AsRef(ctx);
        _ctx.matAlter.Target.DisableMat(_ctx.hoverIndex);
        _ctx.matAlter.Target.DisableMat(_ctx.clickableIndex);
    }
    
    public static Operation<InteractionVisualCtx> DoHoverableOp = new(&DoHoverable);
    public static Logic<InteractionVisualCtx> DoHoverableOpLogic = LogicBuilder<InteractionVisualCtx>.Static.Add(DoHoverableOp).Build();
    static void DoHoverable(InteractionVisualCtx* ctx)
    {
        
        ref InteractionVisualCtx _ctx = ref PtrEX.AsRef(ctx);
        _ctx.matAlter.Target.EnableMat(_ctx.hoverIndex);
        _ctx.matAlter.Target.DisableMat(_ctx.clickableIndex);
    }
    
    public static Operation<InteractionVisualCtx> DoClickableOp = new(&DoClickable);
    public static Logic<InteractionVisualCtx> DoClickableOpLogic = LogicBuilder<InteractionVisualCtx>.Static.Add(DoClickableOp).Build();
    static void DoClickable(InteractionVisualCtx* ctx)
    {
        ref InteractionVisualCtx _ctx = ref PtrEX.AsRef(ctx);
        _ctx.matAlter.Target.DisableMat(_ctx.hoverIndex);
        _ctx.matAlter.Target.EnableMat(_ctx.clickableIndex);
    }
}

public static unsafe class InteractionVisualPredicates
{
    public static Predicate IsHoverable = new(&isHovered);
    static bool isHovered(void* d)
    {
        var targ = PtrEX.VoidPtrAsRef<InteractionVisualCtx>(d).interactable.Target;
        var ret = targ.isWithinRange && !targ.isMouseOver;
        return ret;
    }

    public static Predicate IsClickable = new(&isClickable);
    static bool isClickable(void* d)
    {
        var targ = PtrEX.VoidPtrAsRef<InteractionVisualCtx>(d).interactable.Target;
        var ret = targ.isInteractable;
        return ret;
    }
    
    public static Predicate IsNone = new(&isNone);
    static bool isNone(void* d)
    {
        var targ = PtrEX.VoidPtrAsRef<InteractionVisualCtx>(d).interactable.Target;
        var ret = (!targ.isInteractable) || (!targ.isWithinRange && !targ.isMouseOver);
        return ret;
    }
}
