using Sirenix.OdinInspector;
using UnityEngine;

public class RegionUIAnimEvents : CommonAnimEvents
{
    [Required] public GameObject go_dangerLevelDisplay;
    public void ShowDangerLevel() => go_dangerLevelDisplay.SetActive(true);
}