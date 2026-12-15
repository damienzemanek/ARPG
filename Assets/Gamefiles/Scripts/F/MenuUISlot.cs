using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public enum BtnMenuUIState
{
    Default,
    Locked,
    Equipped
}


public abstract class MenuUISlot<TDependancy, TConfig> : MonoBehaviour
    where TDependancy : class
    where TConfig : class
{
    protected bool markedEmpty;
    
    public Color darkened;
    public Color reallyDarkened;
    public Color defaultColor;

    public BtnMenuUIState state;
    [Required] public TDependancy dependancy;
    [ShowInInspector] public TConfig cfg;
    [Required] public Image bgImg;
    [Required] public Image img;
    [Required] public Sprite defaultSprite;
    [Required] public Sprite emptyBg;
    [FormerlySerializedAs("hoverSprite")] [Required] public Sprite selectSprite;
    [Required] public GameObject go_lock;
    [Required] public GameObject go_check;

    public void InjectAndSetup(TConfig actionCfg)
    {
        this.cfg = actionCfg;
        InjectAndSetupImplementation(actionCfg);
        ForceDefault();
    }

    public void SetupEmpty()
    {
        ResetSlot();
        markedEmpty = true;
        bgImg.sprite = emptyBg;
        img.gameObject.SetActive(false);
    }

    protected abstract void InjectAndSetupImplementation(TConfig actionCfg);

    public void Lock()
    {
        state = BtnMenuUIState.Locked;
        img.color = reallyDarkened;
        bgImg.sprite = defaultSprite;
        go_check.SetActive(false);
        go_lock.SetActive(true);
        Debug.Log("Locked Succesfully");
    }

    public void ResetSlot()
    {
        img.sprite = null;
        cfg = null;
        gameObject.SetActive(false);
    }

    public void ForceDefault()
    {
        if (markedEmpty) return;
        bgImg.sprite = defaultSprite;
        img.color = state == BtnMenuUIState.Locked ? reallyDarkened : darkened;
    }

    public abstract void Default();
    public abstract void Hover();
    public abstract void Select();

    public void Equip()
    {
        state = BtnMenuUIState.Equipped;
        go_check.SetActive(true);
        go_lock.SetActive(false);
    }

    public void Dequip()
    {
        state = BtnMenuUIState.Default;
        go_check.SetActive(false);
        go_lock.SetActive(false);
    }
}
