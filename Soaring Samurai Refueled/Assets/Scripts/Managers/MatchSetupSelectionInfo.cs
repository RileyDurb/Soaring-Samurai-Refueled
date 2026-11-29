using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MatchSetupSelectionInfo: MonoBehaviour
{
    string mSelectedStageName;
    [SerializeField] string mMatchSceneName = "TestArena";
    [SerializeField] string mSceneBeforeStageSelect = "MainMenu";

    public void SetNextStageName(string stageToSelect)
    {
        mSelectedStageName = stageToSelect;
    }

    public string GetSelectedStageName()
    {
        return mSelectedStageName;
    }

    public string GetMatchSceneName()
    {
        return mMatchSceneName;
    }

    public string GetSceneBeforeStageSelectName()
    {
        return mSceneBeforeStageSelect;
    }

}
