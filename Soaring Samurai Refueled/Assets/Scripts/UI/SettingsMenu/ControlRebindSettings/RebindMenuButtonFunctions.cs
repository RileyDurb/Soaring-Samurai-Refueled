using MBT;
using System.Collections;
using System.Collections.Generic;
using System.Security;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RebindMenuButtonFunctions : MonoBehaviour
{
    // Editor accessible variables
    [SerializeField] TMP_Dropdown mInputMapPresetDropdown;
    [SerializeField] InputRebindingOptionSettings mSettings;
    [SerializeField] ControlRebindList mControlsRebindingListObject;
    [SerializeField] Slider mPlayerSelectorSlider;
    [SerializeField] TextMeshProUGUI mSelectedPlayerText;
    [SerializeField] TMP_InputField PlayerProfileNameInput;
    [SerializeField] TextInputDropdown ExistingPlayerProfilesDropdownAndText;

    // private variables
    InputBindingsManager mBindingsManagerRef;
    int mSelectedPlayerIndex = 0;

    // Start is called before the first frame update
    void Start()
    {
        mBindingsManagerRef = PersistentScopeManagers.Instance.GetComponent<InputBindingsManager>();

        MatchStateManager matchMan = LevelScopeManagers.Instance.GetComponent<MatchStateManager>();

        if (matchMan != null)
        {
            mPlayerSelectorSlider.maxValue = matchMan.PlayerList.Count - 1;

        }
        else // probably in a menu
        {
            // Use player manager's count instead, to allow rebinding for all players
            mPlayerSelectorSlider.maxValue = PlayerInputManager.instance.playerCount - 1;
        }

        SetSelectedPlayer(0);


        PopulateInputMappingDropdown();

        RefreshExistingProfilesDropdown();

        PlayerInputManager inputMan = LevelScopeManagers.Instance.GetComponent<PlayerInputManager>();
        inputMan.onPlayerJoined += RecievePlayerJoinedOrLeft; // Subscribe to player joining event so we can reset menu if we have the joining player selected
        inputMan.onPlayerLeft +=RecievePlayerJoinedOrLeft; // Subscribe to player leaving event so we can reset menu if we have the leaving player selected

        //PlayerProfileNameInput
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    private void OnDestroy()
    {
        LevelScopeManagers levelScopedManagers = LevelScopeManagers.Instance;
        if (levelScopedManagers != null)
        {
            PlayerInputManager inputMan = LevelScopeManagers.Instance.GetComponent<PlayerInputManager>();
            if (inputMan != null)
            {
                inputMan.onPlayerJoined -= RecievePlayerJoinedOrLeft; // Subscribe to player joining event so we can reset menu if we have the joining player selected
                inputMan.onPlayerLeft -= RecievePlayerJoinedOrLeft; // Subscribe to player leaving event so we can reset menu if we have the leaving player selected
            }
        }

    }

    public void PopulateInputMappingDropdown()
    {
        mInputMapPresetDropdown.ClearOptions();

        List<string> mInputMapOptions = mSettings.mPresetInputMappingOptionNames;

        List<TMP_Dropdown.OptionData> dropdownOptions = new List<TMP_Dropdown.OptionData>();

        // Make an option for each input map
        for (int i = 0; i < mInputMapOptions.Count; i++)
        {
            TMP_Dropdown.OptionData currOption = new TMP_Dropdown.OptionData();
            currOption.text = mInputMapOptions[i];

            dropdownOptions.Add(currOption);
        }

        mInputMapPresetDropdown.AddOptions(dropdownOptions);
    }

    public void SelectInputMap(int dropdownIndex)
    {
        string selectedMapOption = mInputMapPresetDropdown.options[mInputMapPresetDropdown.value].text;

        mBindingsManagerRef.SetInputMapping(0, selectedMapOption);

        // Refresh the current control list to show the new input mapping
        mControlsRebindingListObject.SetControlListDirty();
    }

    public void SetSelectedPlayer(int newSelectedPlayer)
    {
        mSelectedPlayerIndex = newSelectedPlayer; // Set the player to target for player specific menu items

        // Find target player controller to get name

        MatchStateManager matchMan = LevelScopeManagers.Instance.GetComponent<MatchStateManager>();

        if (matchMan != null)
        {
            List<PlayerCombatController> players = matchMan.PlayerList;
            PlayerCombatController targetPlayer = players.Find((PlayerCombatController player) => { return player.PlayerIndex == mSelectedPlayerIndex; });

            mSelectedPlayerText.text = "Selected Player: " + targetPlayer.PlayerName; // Set player name
        }
        else // probably in the main or a non-level menu, just use player index, at least for now
        {
            mSelectedPlayerText.text = $"Selected Player: Player {mSelectedPlayerIndex + 1}";
        }





        string currentInputMap = mSettings.mDefaultInputMapName;
        InputBindingsManager.PlayerInputBindingInfo selectedPlayerBindingsInfo = mBindingsManagerRef.GetPlayerBindingInfo(mSelectedPlayerIndex);

        if (selectedPlayerBindingsInfo != null)
        {
            currentInputMap = selectedPlayerBindingsInfo.CurrentInputMappingName;
        }



        // Make control list display right control type
        PlayerInput[] playerInputComponents = FindObjectsByType<PlayerInput>(FindObjectsSortMode.None);

        PlayerInput targetPlayerInput = null;
        for (int i = 0; i < playerInputComponents.Length; i++)
        {
            if (playerInputComponents[i].playerIndex == mSelectedPlayerIndex)
            {
                targetPlayerInput = playerInputComponents[i];
                break;
            }
        }

        if (targetPlayerInput == null)
        {
            print($"RebindMenuButtonFunctions:SetSelectedPlayer: No player input of selected player index {mSelectedPlayerIndex} exists");

            ActiveInputTypeManager.ControlMethodTypes errorInputMethodType = ActiveInputTypeManager.ControlMethodTypes.Invalid;
            mControlsRebindingListObject.CurrentControlMethod = errorInputMethodType;

            mControlsRebindingListObject.SetControlListDirty();
            return;
        }

        // Make rebinding menu show the selected action map of the new player
        mControlsRebindingListObject.ActionMapToShow = targetPlayerInput.currentActionMap;


        ActiveInputTypeManager.ControlMethodTypes targetPlayerInputMethodType = ActiveInputTypeManager.GetControlMethodTypeFromInputDevice(targetPlayerInput.devices[0]);
        mControlsRebindingListObject.CurrentControlMethod = targetPlayerInputMethodType;


        // Refesh controls rebinding list now that the map is set
        //mControlsRebindingListObject.PopulateControlEditingMenu();
        mControlsRebindingListObject.SetControlListDirty();

        // Update map dropdown to have the player's map selected
        int currInputMapOptionIndex = mInputMapPresetDropdown.options.FindIndex((TMP_Dropdown.OptionData currOption) => { return currOption.text == currentInputMap; });

        if (currInputMapOptionIndex >= 0)
        {
            mInputMapPresetDropdown.SetValueWithoutNotify(currInputMapOptionIndex);
        }

    }

    public void SetSelectedPlayerThroughSlider()
    {
        SetSelectedPlayer((int)mPlayerSelectorSlider.value);
    }

    public void TriggerInputBindingsSave()
    {
        string profileNameToUse = PlayerProfileNameInput.text;

        bool isDefaultProfile = false;
        if (profileNameToUse == "")
        {
            isDefaultProfile = true;
            profileNameToUse = $"Player {mSelectedPlayerIndex + 1}";
        }

        mControlsRebindingListObject.SaveInputBindings(profileNameToUse);

        if (isDefaultProfile == false)
        {
            PlayerProfileManager profileManager = PersistentScopeManagers.Instance.GetComponent<PlayerProfileManager>();


            // Save to player profile, rebinding if necessary
            if (profileManager.DoesProfileExist(profileNameToUse) == false)
            {
                profileManager.MakePlayerProfile(profileNameToUse);
            }

            profileManager.SetPlayerBindingProfileFile(profileNameToUse, profileNameToUse);

            RefreshExistingProfilesDropdown();
        }

    }

    public void TriggerInputBindingsLoad()
    {
        string playerProfileNameToUse = PlayerProfileNameInput.text;

        bool isDefaultProfile = false;
        if (playerProfileNameToUse == "")
        {
            isDefaultProfile = true;
            playerProfileNameToUse = $"Player {mSelectedPlayerIndex + 1}";
        }

        string bindingsProfileName = "";

        if (isDefaultProfile)
        {
            bindingsProfileName = playerProfileNameToUse;
        }
        else
        {
            PlayerProfileManager profileManager = PersistentScopeManagers.Instance.GetComponent<PlayerProfileManager>();
            
            if (profileManager.DoesProfileExist(playerProfileNameToUse))
            {
                bindingsProfileName = profileManager.GetPlayerBindingProfileFileIdentifier(playerProfileNameToUse);
            }
        }

        mControlsRebindingListObject.LoadInputBindings(bindingsProfileName);
    }

    // Event subscriptions
    public void RecievePlayerJoinedOrLeft(PlayerInput newPlayerInputComp)
    {
        if (mSelectedPlayerIndex == newPlayerInputComp.playerIndex)
        {
            SetSelectedPlayer(newPlayerInputComp.playerIndex);
        }
        //print($"Player {newPlayerInputComp.playerIndex} joined or left");
    }


    // Private helpers
    void RefreshExistingProfilesDropdown()
    {
        List<string> playerProfileNames = PersistentScopeManagers.Instance.GetComponent<PlayerProfileManager>().GetAllProfileNames();


        ExistingPlayerProfilesDropdownAndText.InitializeWithOptions(playerProfileNames);
    }
}
