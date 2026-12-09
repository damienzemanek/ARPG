using System;
using System.Collections;
using System.Collections.Generic;
using EMILtools.Extensions;
using Sirenix.OdinInspector;
using UnityEngine;

public class ItemDistributor : MonoBehaviour
{
    [Required] public Transform itemHLG;
    [Required] public GameObject itemHolderPrefab;
    [Required] public WaitSeconds distributionDelay;
    public RectTransform uiRect;
    public Vector3 adjustedScaleToItemHolders = new Vector3(1, 1, 1);
    
    public void Distrubute(List<RewardConfigData> rewards, Action onEnd) 
        => StartCoroutine(C_DistributeRewards(rewards, onEnd));

    IEnumerator C_DistributeRewards(List<RewardConfigData> rewards, Action onEnd)
    {
        itemHLG.Children().DestroyAll();
        
        foreach (var reward in rewards)
        {
            var newItemHolder = Instantiate(itemHolderPrefab, itemHLG).Get<ItemHolder>();
            bool isAction = reward.item.itemType == Items_SavedDataSO.ItemType.CharacterAction;
            newItemHolder.Init(reward.item, reward.amount, !isAction);
            newItemHolder.transform.localScale = adjustedScaleToItemHolders;
            ProvideReward(reward);
            uiRect?.RefreshLayoutGroupsImmediateAndRecursive();
            yield return distributionDelay.Delay;
            // TODO: SOUND
        }
        
        yield return distributionDelay.Delay;
        onEnd?.Invoke();
    }

    public void ProvideReward(RewardConfigData reward)
    {
        SaverService.Instance.GetSaverAndData<Items_SavedDataSO>(out var saver, out var data);
        data.AddItemData(reward.item.itemData.itemName, reward.item.itemType, reward.amount);
        saver.Save();
    }
}
