using System;
using System.Collections;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CbBtn : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public Image imageTarg;
    
    public Sprite defaultSpr;
    public Sprite hoverSpr;
    public Sprite clickSpr;
    
    public UnityEvent onEnter;
    public UnityEvent onExit;
    public UnityEvent onClick;

    public bool resetToDefaultAfterClick;
    [ShowIf("resetToDefaultAfterClick")] public float resetToDefaultAfterClickDelay = 0.2f;
    
    void Start()
    {
        if(defaultSpr != null && imageTarg != null) imageTarg.sprite = defaultSpr;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        onEnter?.Invoke();
        if(hoverSpr != null && imageTarg != null) imageTarg.sprite = hoverSpr;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        onExit?.Invoke();
        if(defaultSpr != null && imageTarg != null) imageTarg.sprite = defaultSpr;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        onClick?.Invoke();
        if(clickSpr != null && imageTarg != null) imageTarg.sprite = clickSpr;
        if(gameObject.activeInHierarchy)
            StartCoroutine(C_ResetToDefault());
    }

    IEnumerator C_ResetToDefault()
    {
        yield return new WaitForSeconds(resetToDefaultAfterClickDelay);
        if(defaultSpr != null && imageTarg != null) imageTarg.sprite = defaultSpr;
    }
    
    
}