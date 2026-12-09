using System;
using System.Collections.Generic;
using System.Linq;
using EMILtools.Extensions;
using EMILtools.Systems;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;


public class Interactable : MonoBehaviour
{
    public int interactAmounts = 1;
    [ReadOnly] public bool isInteractable;
    [ReadOnly] public bool isWithinRange;
    [ReadOnly] public bool isMouseOver;
    public InteractionCtx ctx;

    public EmilEvent onAvaliableInteract;
    public EmilEvent onNotAvaliableInteract;
    public InterfaceCasted<IRePollable> RePollableUpdated;

    void Awake()
    {
        ctx ??= new InteractionCtx();
        ctx.interactedWith = this;
    }

    [Serializable]
    public class InteractionCtx
    {
        [ReadOnly] public Interactable interactedWith;
        public List<EmilEvent<Interactable>> interactions = new();
        public void PerformInteracts() => interactions.ForEach(e => e.Invoke(this.interactedWith));
    }
    
    public void SetWithinRange(bool v)
    {
        if (!hasInteractsLeft()) return;
        isWithinRange = v;
        UpdateInteractability();
    }
    
    public void SetMouseOver(bool v)
    {
        if (!hasInteractsLeft()) return;
        isMouseOver = v;
        UpdateInteractability();
    }

    bool hasInteractsLeft()
    {
        if (interactAmounts > 0) return true;
        isMouseOver = false;
        isWithinRange = false;
        isInteractable = false;
        return false;
    }
    
    void UpdateInteractability()
    {
        var prev = isInteractable;
        isInteractable = isWithinRange && isMouseOver;
        if (prev != isInteractable)
        {
            if (isInteractable) onAvaliableInteract.Invoke(gameObject);
            else onNotAvaliableInteract?.Invoke(gameObject);
        }
        RePollableUpdated.GetCasted.RePoll();
    }

    public void TryInteract()
    {
        if (!isInteractable) return;
        ctx.PerformInteracts();
        interactAmounts--;
        hasInteractsLeft();
        UpdateInteractability();
    }
}