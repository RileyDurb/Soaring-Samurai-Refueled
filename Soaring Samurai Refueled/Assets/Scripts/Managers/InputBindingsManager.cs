using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputBindingsManager : MonoBehaviour
{
    public class PlayerInputBindingInfo
    {
        public int PlayerIndex;
        public string CurrentInputMappingName;
    }
    
    // Public events
    public Action<int, string> OnInputMappingSwitch; // Called when input mapping is switched. Param1: Player index whose mapping was switched. param2: new input mapping name

    List<PlayerInputBindingInfo> mPlayerBindingInfo = new List<PlayerInputBindingInfo>();

    PlayerInput mCurrRebindingPlayerInput;

    [SerializeField] InputRebindingOptionSettings mSettings;

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void SetInputMapping(int playerIndex, string inputMappingName)
    {
        // Makes or gets the binding info for this player index
        PlayerInputBindingInfo targetPlayerBindingInfo = GetPlayerBindingInfo(playerIndex);

        if (targetPlayerBindingInfo == null)
        {
            targetPlayerBindingInfo = new PlayerInputBindingInfo();
            mPlayerBindingInfo.Add(targetPlayerBindingInfo);
        }

        // Tell all listeners about the binding switch, to actually apply the binding map to the input component
        OnInputMappingSwitch.Invoke(playerIndex, inputMappingName);

        // Save binding info in the manager
        targetPlayerBindingInfo.CurrentInputMappingName = inputMappingName;
    }

    public PlayerInputBindingInfo GetPlayerBindingInfo(int playerIndex)
    {
        PlayerInputBindingInfo info = mPlayerBindingInfo.Find((PlayerInputBindingInfo currBindingInfo) => { return currBindingInfo.PlayerIndex == playerIndex; });

        return info;
    }

    public void SetCurrRebindingPlayer(PlayerInput selectedPlayerInputComp)
    {
        mCurrRebindingPlayerInput = selectedPlayerInputComp;
    }

    public PlayerInput GetCurrRebindingPlayer()
    {
        return mCurrRebindingPlayerInput;
    }

    public void SaveInputBindings(string fileIdentifierName, InputActionMap mapToSaveFrom)
    {
        string currBindingOverridesJSON = mapToSaveFrom.SaveBindingOverridesAsJson();

        string saveFilepath = FileIOHelpers.GetEnvironmentRelevantSaveFilePath() + "PlayerSettings/InputBindings";

        // Make a telemetry directory if it doesn't already exist
        if (Directory.Exists(saveFilepath) == false)
        {
            Directory.CreateDirectory(saveFilepath);
        }

        saveFilepath += $"/{mSettings.ControlFilenamePrefix}_{fileIdentifierName}.json";
        StreamWriter writer = new StreamWriter(saveFilepath, false);

        writer.WriteLine(currBindingOverridesJSON);
        writer.Close();

    }


    public void LoadInputBindings(string fileIdentifierName, InputActionMap mapToLoadOnto)
    {
        string filepath = FileIOHelpers.GetEnvironmentRelevantSaveFilePath() + "PlayerSettings/InputBindings/";
        filepath += $"{mSettings.ControlFilenamePrefix}_{fileIdentifierName}.json";

        if (File.Exists(filepath) == false)
        {
            print($"ControlRebindList:LoadInputBindings: Bindings for name Player {fileIdentifierName} do not exist");
            return;
        }

        string readBindingOverridesJSON = File.ReadAllText(filepath);

        if (readBindingOverridesJSON == "\r\n")
        {
            print($"ControlRebindList:LoadInputBindings: Bindings for name Player {fileIdentifierName} exist, but contain no remaps");
            return;
        }

        mapToLoadOnto.LoadBindingOverridesFromJson(readBindingOverridesJSON);
    }
}
