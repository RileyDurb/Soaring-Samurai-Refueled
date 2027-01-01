using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MatchSetupSelectionInfo: MonoBehaviour
{
    class PlayerCharacterSetupPackage
    {
        [Header("Character Selection")]
        public CharacterDataManager.Characters SelectedCharacterColor;
        public bool HasSelectedCharacter = false;

        [Header("Profile Selection")]

        public string PlayerProfileName;
        public bool HasPlayerProfile = false;
        public bool IsDefaultPlayerProfile = true;
    }

    string mSelectedStageName;
    [SerializeField] string mDefaultSelectedStageName;
    [SerializeField] string mMatchSceneName = "TestArena";
    [SerializeField] string mSceneBeforeStageSelect = "MainMenu";

    List<int> mPlayerSpawnOrder = new List<int>();

    Dictionary<int, PlayerCharacterSetupPackage> mPlayerCharacterSetups = new Dictionary<int, PlayerCharacterSetupPackage>();
    public void SetNextStageName(string stageToSelect)
    {
        mSelectedStageName = stageToSelect;
    }

    public string GetSelectedStageName()
    {
        return mSelectedStageName;
    }

    public string GetDefaultStageName()
    {
        return mDefaultSelectedStageName;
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

    public void SetCharacterForPlayer(int playerIndex, CharacterDataManager.Characters selectedCharacter)
    {

        if (mPlayerCharacterSetups.ContainsKey(playerIndex) == false)
        {
            mPlayerCharacterSetups.Add(playerIndex, new PlayerCharacterSetupPackage());
        }

        PlayerCharacterSetupPackage setupPackage = mPlayerCharacterSetups[playerIndex];
        setupPackage.HasSelectedCharacter = true;
        setupPackage.SelectedCharacterColor = selectedCharacter;
    }

    public CharacterDataManager.Characters GetSelectedCharacterForPlayer(int playerIndex)
    {
        if (mPlayerCharacterSetups.ContainsKey(playerIndex) == false)
        {
            mPlayerCharacterSetups.Add(playerIndex, new PlayerCharacterSetupPackage());
        }

        return mPlayerCharacterSetups[playerIndex].SelectedCharacterColor;
    }

    public bool HasSelectedCharacterForPlayer(int playerIndex)
    {
        if (mPlayerCharacterSetups.ContainsKey(playerIndex) == false || mPlayerCharacterSetups[playerIndex].HasSelectedCharacter == false)
        {
            return false;
        }
        else 
        {
            return true;
        }
    }
    
    public void SetProfileForPlayer(int playerIndex, string profileName, bool isDefaultProfile = false)
    {
        if (mPlayerCharacterSetups.ContainsKey(playerIndex) == false)
        {
            mPlayerCharacterSetups.Add(playerIndex, new PlayerCharacterSetupPackage());
        }

        PlayerCharacterSetupPackage setupPackage = mPlayerCharacterSetups[playerIndex];
        setupPackage.PlayerProfileName = profileName;
        setupPackage.HasPlayerProfile = true;
        setupPackage.IsDefaultPlayerProfile = isDefaultProfile;
    }
    public string GetSelectedProfileForCharacter(int playerIndex)
    {
        if (mPlayerCharacterSetups.ContainsKey(playerIndex) == false)
        {
            mPlayerCharacterSetups.Add(playerIndex, new PlayerCharacterSetupPackage());
        }

        return mPlayerCharacterSetups[playerIndex].PlayerProfileName;
    }

    public bool HasSelectedProfileForPlayer(int playerIndex)
    {
        if (mPlayerCharacterSetups.ContainsKey(playerIndex) == false || mPlayerCharacterSetups[playerIndex].HasPlayerProfile == false)
        {
            return false;
        }
        else
        {
            return true;
        }
    }

    public bool IsPlayerProfileDefault(int playerIndex)
    {
        if (mPlayerCharacterSetups.ContainsKey(playerIndex) == false)
        {
            return false;
        }
        else if (mPlayerCharacterSetups[playerIndex].IsDefaultPlayerProfile)
        {
            return true;
        }
        else
        {
            return false;
        }
    }
}
