using DesignPatterns.CreationalPatterns;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;


public class RegionUI : Singleton<RegionUI>
{
    [Required] public TextMeshProUGUI txt_regionName;
    [Required] public GameObject regionUI;
    [Required] public GameObject go_subRegionDisplay;
    [Required] public TextMeshProUGUI txt_subRegionName;
    [Required] public TextMeshProUGUI txt_subRegion_RegionName;
    [Required] public TextMeshProUGUI txt_dangerLevlText;

    protected override void Awake()
    {
        go_subRegionDisplay.gameObject.SetActive(false);
    }

    public void DisplayRegionUI(string regionName)
    {
        txt_regionName.text = regionName;
        regionUI.SetActive(true);
    }

    public void DisplaySubRegion(string subRegionName, string regionName, int dangerLevel)
    {
        txt_subRegionName.text = subRegionName;
        txt_subRegion_RegionName.text = regionName;
        go_subRegionDisplay.SetActive(true); 
        txt_dangerLevlText.text = "ENEMY DANGER LEVEL: " + dangerLevel;
    }
    
}
