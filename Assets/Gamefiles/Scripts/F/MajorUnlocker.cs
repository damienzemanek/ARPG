using DesignPatterns.CreationalPatterns;
using DG.Tweening;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MajorUnlocker : Singleton<MajorUnlocker>
{
    [Required] public GameObject display;
    [Required] public PlayerSO_MethodVTable playerMethods;
    [Required] public TextMeshProUGUI txt_unlockName;
    [Required] public TextMeshProUGUI txt_unlockLabel;
    [Required] public Transform tweenStartPos;
    [Required] public Transform tweenEndPos;
    public Ease tweenEase = Ease.OutBack;
    
    
    [BoxGroup("Character")] [Required] public GameObject bg_unlockRed; 
    [BoxGroup("Character")] [Required] public GameObject go_charMainArt; 
    [BoxGroup("Character")] [Required] public Image img_unlockMainArt;
    [BoxGroup("Character")] [Required] public string unlockLabelText = "NEW CHARACTER UNLOCKED";

    
    [BoxGroup("Equipment")] [Required] public GameObject bg_unlockBlue;
    [BoxGroup("Equipment")] [Required] public GameObject go_equipMainArt;
    [BoxGroup("Equipment")] [Required] public Image img_unlockEquipmentArt;
    [BoxGroup("Equipment")] [Required] public string unlockLabelText_equipment = "NEW EQUIPMENT UNLOCKED";
    
    public void ResetUnlocker()
    {
        bg_unlockRed.SetActive(false);
        bg_unlockBlue.SetActive(false);
        go_charMainArt.SetActive(false);
        go_equipMainArt.SetActive(false);
        img_unlockMainArt.sprite = null;
        img_unlockEquipmentArt.sprite = null;
        txt_unlockName.text = "";
        txt_unlockLabel.text = "NEW UNLOCK";
    }

    public void Unlock()
    {
        ResetUnlocker();
        display.SetActive(true);
        playerMethods.CallPlayerEvent(null, PlayerEvents.PlayerEvent.StopPlayerMovement);
    }
    
    public void UnlockCharacter(CharacterConfig characterCfg)
    {
        Unlock();
        txt_unlockName.text = characterCfg.occupantName;
        txt_unlockLabel.text = unlockLabelText;
        bg_unlockRed.SetActive(true);
        go_charMainArt.SetActive(true);
        img_unlockMainArt.sprite = characterCfg.mainArt;
        go_charMainArt.transform.position = tweenStartPos.position;
        var Sequence = DOTween.Sequence();
        Sequence.Append(go_charMainArt.transform.DOMove(tweenEndPos.position, 0.5f).SetEase(tweenEase));
        Sequence.Play();
    }
    
    public void UnlockEquipment(EquipmentConfig equipmentCfg)
    {
        Unlock();
        txt_unlockName.text = equipmentCfg.equipmentEffect.effectName;
        txt_unlockLabel.text = unlockLabelText_equipment;
        bg_unlockBlue.SetActive(true);
        go_equipMainArt.SetActive(true);
        img_unlockEquipmentArt.sprite = equipmentCfg.icon;
    }

    public void ExitUnlocker()
    {
        ResetUnlocker();
        display.SetActive(false);
        playerMethods.CallPlayerEvent(PlayerInstance.Instance.gameObject, PlayerEvents.PlayerEvent.ReEnablePlayerMovement);
        playerMethods.CallPlayerEvent(PlayerInstance.Instance.gameObject, PlayerEvents.PlayerEvent.SaveCurrentPosition);
    }
    
    
}