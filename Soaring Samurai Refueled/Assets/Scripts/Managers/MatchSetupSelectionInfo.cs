using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MatchSetupSelectionInfo: MonoBehaviour
{
    string mSelectedStageName;
    [SerializeField] string mMatchSceneName = "TestArena";
    [SerializeField] string mSceneBeforeStageSelect = "MainMenu";

    List<int> mPlayerSpawnOrder = new List<int>();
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

    public void SetPlayerSpawnOrder(int playerIndex, int positionInOrder)
    {
        // Make sure array is as long as the position (should not have gaps in the order aside from what gets filled with CPUs, so we can investigate if this occurs, but this is needed because later positions may get selected before earlier ones, or earlier ones may be filled with CPUs)
        while (mPlayerSpawnOrder.Count - 1 < positionInOrder)
        {
            mPlayerSpawnOrder.Add(-1);
        }

        mPlayerSpawnOrder[positionInOrder] = playerIndex;
    }

    public List<int> GetPlayerSpawnOrder()
    {
        return mPlayerSpawnOrder;
    }
}
