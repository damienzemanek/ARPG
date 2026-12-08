using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

public class MajorUnlocker : MonoBehaviour
{
    [Required] public Transform tweenStartPos;
    [Required] public Transform tweenEndPos;
    
    
    [BoxGroup("Character")] [Required] public GameObject bg_unlockRed; // for character
    [BoxGroup("Character")] [Required] public Image img_unlockMainArt;

    
    
    
    [BoxGroup("Equipment")] [Required] public GameObject bg_unlockBlue; // for equipment
    [BoxGroup("Equipment")] [Required] public Image img_unlockEquipmentArt;
    
    
    
    
    public void UnlockCharacter(CharacterConfig characterCfg)
    {
        bg_unlockRed.SetActive(true);
        bg_unlockBlue.SetActive(false);
    }
    
    public void UnlockEquipment(EquipmentConfig equipmentCfg)
    {
        bg_unlockRed.SetActive(false);
        bg_unlockBlue.SetActive(true);
    }
    
    
}