using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

public class PlayerProfileManager : MonoBehaviour
{
    public enum PlayerProfileError
    {
        None,
        DuplicateNameExists
    }

    [System.Serializable]
    public class PlayerSettingsProfile
    {
        [Header("Main Settings")]
        public string Name = "";

        [Header("Input Settings")]
        public string BindingsProfileFileIdentifier = ""; // Name (that is passed into the bindings manager, so name without the file prefix and extension) that the bindings are saved under


        //[Header("Last Saved Information")]
        //public int LastPlayerIndex = -1; // Might want to add this, for e

    }

    List<PlayerSettingsProfile> mSavedPlayerProfiles = new List<PlayerSettingsProfile>();
    string mPlayerProfileFilenamePrefix = "PlayerProfile";
    string mPlayerSettingsFolderHierarchy = "PlayerSettings/PlayerProfiles";

    // Start is called before the first frame update
    void Start()
    {
        LoadAllPlayerProfiles();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
    // public interface ////////////////////////////////////////////////////////////////////////////////
    public void SetPlayerBindingProfileFile(string playerName, string bindingProfileIdentifierName)
    {
        PlayerSettingsProfile playerProfile = GetSettingsProfile(playerName);

        // Make sure player profile existed
        if (playerProfile == null)
        {
            print($"PlayerProfileManager:SetPlayerBindingProfileFile: could not find profile for player name{playerName}");
            return;
        }

        playerProfile.BindingsProfileFileIdentifier = bindingProfileIdentifierName;

        SaveAllPlayerProfiles();
    }

    public string GetPlayerBindingProfileFileIdentifier(string playerName)
    {
        PlayerSettingsProfile playerProfile = GetSettingsProfile(playerName);

        // Make sure player profile existed
        if (playerProfile == null)
        {
            print($"PlayerProfileManager:GetPlayerBindingProfileFileIdentifier: could not find profile for player name{playerName}");
            return "";
        }

        return playerProfile.BindingsProfileFileIdentifier;
    }

    public PlayerProfileError MakePlayerProfile(string playerName)
    {
        PlayerSettingsProfile playerProfile = GetSettingsProfile(playerName);

        if (playerProfile != null)
        {
            return PlayerProfileError.DuplicateNameExists;
        }

        playerProfile = new PlayerSettingsProfile();
        playerProfile.Name = playerName;

        mSavedPlayerProfiles.Add(playerProfile); // Add to list of profiles

        // Save profile as a file
        string fileSavePath = FileIOHelpers.GetEnvironmentRelevantSaveFilePath() + mPlayerSettingsFolderHierarchy;

        // Make a profile directory if it doesn't already exist
        if (Directory.Exists(fileSavePath) == false)
        {
            Directory.CreateDirectory(fileSavePath);
        }

        string currProfileAsJson = JsonUtility.ToJson(playerProfile, true);
        StreamWriter writer = new StreamWriter(fileSavePath + "/" + mPlayerProfileFilenamePrefix + "_" + playerProfile.Name + ".json", false);
        writer.WriteLine(currProfileAsJson);
        writer.Close();

        return PlayerProfileError.None;
    }

    public List<string> GetAllProfileNames()
    {
        List<string> settingsProfileNames = new List<string>();
        
        for (int  i = 0; i < mSavedPlayerProfiles.Count; i++)
        {
            settingsProfileNames.Add(mSavedPlayerProfiles[i].Name);
        }

        return settingsProfileNames;
    }

    public bool DoesProfileExist(string profileName)
    {
        return GetSettingsProfile(profileName) != null;
    }

    // Private helpers /////////////////////////////////////////////////////////////////////////////////

    private PlayerSettingsProfile GetSettingsProfile(string playerName)
    {
        PlayerSettingsProfile foundSettngsProfile = mSavedPlayerProfiles.Find((PlayerSettingsProfile currProfile) => { return currProfile.Name == playerName; });

        return foundSettngsProfile;
    }

    private void SaveAllPlayerProfiles()
    {
        string fileSavePath = FileIOHelpers.GetEnvironmentRelevantSaveFilePath() + mPlayerSettingsFolderHierarchy;
        for (int i = 0; i <  mSavedPlayerProfiles.Count; i++)
        {
            PlayerSettingsProfile currProfile = mSavedPlayerProfiles[i];
            string currProfileAsJson = JsonUtility.ToJson(currProfile, true);
            StreamWriter writer = new StreamWriter(fileSavePath + "/" + mPlayerProfileFilenamePrefix + "_" + currProfile.Name + ".json", false);
            writer.WriteLine(currProfileAsJson);
            writer.Close();
        }
    }



    private void LoadAllPlayerProfiles()
    {
        mSavedPlayerProfiles.Clear();

        string profilesFilepath = FileIOHelpers.GetEnvironmentRelevantSaveFilePath() + mPlayerSettingsFolderHierarchy;

        // Return early if no profiles exist
        if (Directory.Exists(profilesFilepath) == false)
        {
            return;
        }

        string[] allPlayerProfiles = Directory.GetFiles(profilesFilepath);

        // Load all the profiles from JSON
        for (int i = 0; i < allPlayerProfiles.Length; i++)
        {
            string profileAsJSON = File.ReadAllText(allPlayerProfiles[i]);

            PlayerSettingsProfile loadedProfile = new PlayerSettingsProfile();
            JsonUtility.FromJsonOverwrite(profileAsJSON, loadedProfile);

            mSavedPlayerProfiles.Add(loadedProfile);
        }

        // set up any data from existing players that are using the profile

    }


}
