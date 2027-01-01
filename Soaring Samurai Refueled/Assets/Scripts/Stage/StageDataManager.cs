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
        public StageStats StartingStatsObject;
        public List<StageStats> StageSectionList = new List<StageStats>();
        public int StartingStageSectionIndex = -1; //  Defaults to the starting stage stats 
    }

    // public variables
    [SerializeField] public StageStats mCurrStageSectionStats;

    // Private variables
    public StageInfo mCurrStageInfo;
    int mCurrStageSectionIndex = -1;

    //StageStats mCurrStageSection;

    [SerializeField] private AvailableStageGroup mAvailableStageList;

    public Action<StageInfo> mOnStageChanged;
    public Action<StageStats> mOnStageSectionChanged;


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

        mCurrStageSectionStats = targetStage.StartingStatsObject;

        mCurrStageSectionIndex = targetStage.StageSectionList.FindIndex((StageStats currStats) => { return mCurrStageSectionStats.name == currStats.name; });

        mCurrStageInfo = targetStage;


        if (mOnStageChanged != null)
        {
            mOnStageChanged.Invoke(targetStage);
        }

        mOnStageSectionChanged?.Invoke(mCurrStageSectionStats);

        return true; // Stage exists and was set, return success
    }

    // Set stage section
    public bool SetStageSection(int sectionPosition)
    {
        if (mCurrStageInfo.StageSectionList.Count <= sectionPosition || mCurrStageInfo.StageSectionList[sectionPosition] == null)
        { 
            print("StageDataManager:SetStageSelection: No section at index" + sectionPosition + " exists");
            return false;
        }

        mCurrStageSectionStats = mCurrStageInfo.StageSectionList[sectionPosition];

        mCurrStageSectionIndex = sectionPosition;

        mOnStageSectionChanged?.Invoke(mCurrStageSectionStats);

        return true;

        //if (mOnSt)
    }

    //public bool AdvanceStageSectionToTheRight()
    //{
    //    int nextStageSectionIndex = mCurrStageInfo 
    //}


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
