using System;
using System.Collections.Generic;
using UnityEngine;

public class SubRegion : MonoBehaviour
{
    public string regionName;
    public List<BattleConfig> battleConfigs = new();
    public List<SubRegionRewardContainer> rewards = new();
    public int dangerLevel;

    [Serializable]
    public class SubRegionRewardContainer
    {
        public List<RewardConfigData> rewards;
    }

    public void EnteredSubRegion() => RegionTracker.Instance.EnteredSubRegion(this);
}