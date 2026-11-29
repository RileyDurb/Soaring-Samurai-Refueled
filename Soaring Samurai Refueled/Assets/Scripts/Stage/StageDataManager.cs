using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StageDataManager : MonoBehaviour
{
    // Public definitions
    [System.Serializable]
    public class StageInfo
    {
        public enum StageSizeType
        {
            TightSqueeze,
            Small,
            Medium,
            Large,
            Massive
        }
        public string Name;
        public StageSizeType SizeType;
        public StageStats StatsObject;
    }

    // public variables
    [SerializeField] public StageStats mStageStats;


    [SerializeField] private AvailableStageGroup mAvailableStageList;

    public Action<StageInfo> mOnStageChanged;


    public List<StageInfo> GetAvailableStages()
    {
        return mAvailableStageList.mAvailableStages;
    }

    // Tries to set stage to stage with matching name, and returns whether the set was successful
    public bool SetStage(string newStageName)
    {
  
        StageInfo targetStage = mAvailableStageList.mAvailableStages.Find((StageInfo currStage) => { return currStage.Name == newStageName; });
        if (targetStage == null)
        {
            print("StageDataManager:SetStage: Stage of name " + newStageName + " could be found.");
            return false;
        }

        mStageStats = targetStage.StatsObject;

        if (mOnStageChanged != null)
        {
            mOnStageChanged.Invoke(targetStage);
        }

        return true; // Stage exists and was set, return success
    }

    public StageInfo GetStageInfo(string stageName)
    {
        StageInfo foundInfo = mAvailableStageList.mAvailableStages.Find((StageInfo currStageInfo) => { return currStageInfo.Name == stageName; });

        if (foundInfo == null)
        {
            print($"StageDataManager:GetStageInfo: No stage could be found for name {stageName}");
            return null;
        }

        return foundInfo;
    }
}
