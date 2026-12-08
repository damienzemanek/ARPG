using System;
using System.Collections;
using System.Collections.Generic;
using EMILtools.Extensions;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;

public class Upgrader : MonoBehaviour
{
    [Required] public Animator animator;
    public string animName = "Upgrade";
    public float mutateStatsDelay = 0.5f;

    [Required] public TextMeshProUGUI txt_newLvl;
    [Required] public GameObject go_stats;
    [Required] public GameObject go_cont_btn;
    [Required] public RectTransform rect_stats;

    [Required] public GameObject go_newActions;
    [Required]  public ItemDistributor itemDistributor;
    
    public TextMeshProUGUI txt_ap;
    public TextMeshProUGUI txt_dmg;
    public TextMeshProUGUI txt_armor;
    public TextMeshProUGUI txt_health;

    public TextMeshProUGUI txt_delta_ap;
    public TextMeshProUGUI txt_delta_dmg;
    public TextMeshProUGUI txt_delta_armor;
    public TextMeshProUGUI txt_delta_health;

    void Awake() => ResetUpgrader();

    public void ResetUpgrader()
    {
        animator.gameObject.SetActive(false);
        go_newActions.SetActive(false);
    }

    public void Upgrade(int newLvl, 
        CharacterConfig.CharacterStatDeltas currStats, 
        CharacterConfig.CharacterStatDeltas deltaStats,
        List<RewardConfigData> rewards)
    {
        go_newActions.SetActive(false);
        itemDistributor.itemHLG.Children().DestroyAll();
        rect_stats.RefreshLayoutGroupsImmediateAndRecursive();

        go_cont_btn.gameObject.SetActive(false);
        go_stats.SetActive(false);
        txt_newLvl.text = "New Level! Lvl: " + newLvl;
        txt_ap.text = currStats.ap.ToString();
        txt_dmg.text = currStats.damage.ToString();
        txt_armor.text = currStats.armor.ToString();
        txt_health.text = currStats.health.ToString();
        
        txt_ap.color = Color.white;
        txt_dmg.color = Color.white;
        txt_armor.color = Color.white;
        txt_health.color = Color.white;
        
        txt_delta_ap.text = deltaStats.ap > 0 ? "+" + deltaStats.ap : "";
        txt_delta_dmg.text = deltaStats.damage > 0 ? "+" + deltaStats.damage : "";
        txt_delta_armor.text = deltaStats.armor > 0 ? "+" + deltaStats.armor : "";
        txt_delta_health.text = deltaStats.health > 0 ? "+" + deltaStats.health : "";
        
        rect_stats.RefreshLayoutGroupsImmediateAndRecursive();
        animator.PlayOnEnd(animName, () =>  StartCoroutine(C_FinishUpgrade(currStats, deltaStats, rewards)));
    }

    public IEnumerator C_FinishUpgrade(
        CharacterConfig.CharacterStatDeltas currStats,
        CharacterConfig.CharacterStatDeltas deltaStats,
        List<RewardConfigData> rewards)
    {
        go_stats.SetActive(true);
        yield return new WaitForSeconds(mutateStatsDelay);

        if (deltaStats.ap > 0)
        {
            txt_ap.color = Color.green;
            txt_ap.text = (currStats.ap + deltaStats.ap).ToString();

        }

        if (deltaStats.damage > 0)
        {
            txt_dmg.color = Color.green;
            txt_dmg.text = (currStats.damage + deltaStats.damage).ToString();

        }

        if (deltaStats.armor > 0)
        {
            txt_armor.color = Color.green;
            txt_armor.text = (currStats.armor + deltaStats.armor).ToString();
        }

        if (deltaStats.health > 0)
        {
            txt_health.color = Color.green;
            txt_health.text = (currStats.health + deltaStats.health).ToString();
        }
        
        txt_delta_ap.text = "";
        txt_delta_dmg.text = "";
        txt_delta_armor.text = "";
        txt_delta_health.text = "";
        
        rect_stats.RefreshLayoutGroupsImmediateAndRecursive();

        yield return new WaitForSeconds(0.3f);

        if (rewards.Count > 0)
        {
            go_newActions.SetActive(true);
            itemDistributor.Distrubute(rewards, () => go_cont_btn.gameObject.SetActive(true));
        }
        else 
            go_cont_btn.gameObject.SetActive(true);
    }
    
}
