using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DebugMenuFunctions : MonoBehaviour
{
    [SerializeField] GameObject DebugMenuToggleRef;
    [SerializeField] TMP_Dropdown CharacterSelectDropdownRef;
    [SerializeField] Slider PlayerToChangeSlider;
    [SerializeField] TextMeshProUGUI SelectedPlayerText;
    [SerializeField] TMP_Dropdown CPUModeDropdown;
    [SerializeField] TMP_Dropdown StageSelectDropdown;
    [SerializeField] Button CPU1Toggle;
    [SerializeField] Button CPU2Toggle;

    StageDataManager mStageDataManagerObject;

    int mSelectedPlayerIndex = 0;
    // Start is called before the first frame update
    void Start()
    {
        DebugMenuToggleRef.GetComponent<Toggle>().SetIsOnWithoutNotify(SimManager.Instance.DebugModeOn);

        CharacterSelectDropdownRef.ClearOptions(); // Clears any default options
        CharacterVisuals characters = PersistentScopeManagers.Instance.GetComponent<CharacterDataManager>().GetCharacterVisualData();

        // Adds am option for each character
        List<TMP_Dropdown.OptionData> characterSelectOptions = new List<TMP_Dropdown.OptionData>();
        foreach (CharacterDataManager.Characters character in Enum.GetValues(typeof(CharacterDataManager.Characters)))
        {
            CharacterVisuals.CharacterVisualData currCharacter = characters.GetCharacterVisuals(character);
            TMP_Dropdown.OptionData option = new TMP_Dropdown.OptionData();
            option.text = character.ToString().Replace("Player", "");

            characterSelectOptions.Add(option);
        }

        CharacterSelectDropdownRef.AddOptions(characterSelectOptions);

        // Initialize items for CPU Mode selector
        CPUModeDropdown.ClearOptions();
        List<TMP_Dropdown.OptionData> cpuModeSelectOptions = new List<TMP_Dropdown.OptionData>();
        foreach (AIBehaviour.AIMode mode in Enum.GetValues(typeof(AIBehaviour.AIMode)))
        {
            TMP_Dropdown.OptionData option = new TMP_Dropdown.OptionData();
            option.text = mode.ToString();

            cpuModeSelectOptions.Add(option);
        }
        CPUModeDropdown.AddOptions(cpuModeSelectOptions);

        CPUModeDropdown.onValueChanged.AddListener(SelectCPUMode); // Add select event to occur when value is changed

        // Set number of players for player edit target slider

        MatchStateManager matchMan = LevelScopeManagers.Instance.GetComponent<MatchStateManager>();

        if (matchMan != null)
        {
            PlayerToChangeSlider.maxValue = matchMan.PlayerList.Count - 1;

        }
        else // probably in a menu
        {
            // Use player manager's count instead, to allow rebinding for all players
            PlayerToChangeSlider.maxValue = PlayerInputManager.instance.playerCount - 1;
        }


        // Get stage data
        mStageDataManagerObject = PersistentScopeManagers.Instance.GetComponent<StageDataManager>();

        StageSelectDropdown.ClearOptions();
        List<StageDataManager.StageInfo> stages = mStageDataManagerObject.GetAvailableStages();
        List<TMP_Dropdown.OptionData> stageSelectOptions = new List<TMP_Dropdown.OptionData>();
        foreach (StageDataManager.StageInfo stage in stages)
        {
            TMP_Dropdown.OptionData option = new TMP_Dropdown.OptionData();
            option.text = stage.Name;
            stageSelectOptions.Add(option);
        }

        StageSelectDropdown.AddOptions(stageSelectOptions);

        StageSelectDropdown.onValueChanged.AddListener(SelectStage);

        CPU1Toggle.onClick.AddListener(() => { ToggleCPUModeSpecificPlayer(0); });
        CPU2Toggle.onClick.AddListener(() => { ToggleCPUModeSpecificPlayer(1); });
    }

    public void ToggleDebugMode()
    {
        // Toggle debug mode state
        SimManager.Instance.DebugModeOn = !SimManager.Instance.DebugModeOn;
    }

    public void SetAllPlayersToLowHealth()
    {
        LevelScopeManagers.Instance.GetComponent<DebugHotkeyManager>().DebugSetPlayerHealthToLow();
    }

    public void SetRoundTimeToLow()
    {
        LevelScopeManagers.Instance.GetComponent<DebugHotkeyManager>().SetRoundTime(3.0f);
    }

    public void ResetRoundTime()
    {
        MatchStateManager matchStateMan = LevelScopeManagers.Instance.GetComponent<MatchStateManager>();

        if (matchStateMan)
        {
            LevelScopeManagers.Instance.GetComponent<DebugHotkeyManager>().SetRoundTime(matchStateMan.MatchStats.MaxRoundTime);
        }
    }

    public void SelectCharacter(int optionIndex)
    {
        int targetPlayerIndex = mSelectedPlayerIndex;


        CharacterDataManager.Characters characterToBe = CharacterDataManager.Characters.BluePlayer;
        bool optionWasValid = Enum.TryParse(CharacterSelectDropdownRef.options[optionIndex].text + "Player", out characterToBe);

        if (optionWasValid == false)
        {
            print("DebugMenuFunctions:SelectCharacter: no character enum matched player option " + CharacterSelectDropdownRef.options[optionIndex].text);
            return;
        }

        // Save this as the newly selected character color for when the match restarts
        PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().SetCharacterForPlayer(mSelectedPlayerIndex, characterToBe);

        // Set the character color directly
        MatchStateManager matchStateMan = LevelScopeManagers.Instance.GetComponent<MatchStateManager>();

        if (matchStateMan)
        {

            List<PlayerCombatController> players = LevelScopeManagers.Instance.GetComponent<MatchStateManager>().PlayerList;

            PlayerCombatController targetPlayer = players.Find((PlayerCombatController player) => { return player.PlayerIndex == mSelectedPlayerIndex; });

            if (targetPlayer == null)
            {
                print("DebugMenuFunctions:SelectCharacter: no player of index " + targetPlayerIndex.ToString() + " could be found.");
                return;
            }

            targetPlayer.SetCharacterVisuals(characterToBe);
        }

    }

    public void SelectCPUMode(int optionIndex)
    {

        // Get selected player
        int targetPlayerIndex = mSelectedPlayerIndex;

        MatchStateManager matchStateMan = LevelScopeManagers.Instance.GetComponent<MatchStateManager>();

        // Make sure the match state manager exists (debug menu is accessible outside of a level, which is where it exists)
        if (matchStateMan == null)
        {
            return;
        }

        List<PlayerCombatController> players = matchStateMan.PlayerList;

        PlayerCombatController targetPlayer = players.Find((PlayerCombatController player) => { return player.PlayerIndex == mSelectedPlayerIndex; });
        if (targetPlayer == null)
        {
            print("DebugMenuFunctions:SelectCPUMode: no player of index " + targetPlayerIndex.ToString() + " could be found.");
            return;
        }

        // Get selectied option as an AI mode enum
        AIBehaviour.AIMode modeToChangeTo = AIBehaviour.AIMode.PlayerInput;
        bool modeWasValid = Enum.TryParse(CPUModeDropdown.options[optionIndex].text, out modeToChangeTo);

        if (modeWasValid == false)
        {
            print("DebugModeFunctions:SelectCPUMode: no AI mode matched player option " + CPUModeDropdown.options[optionIndex].text);
            return;
        }

        targetPlayer.GetComponent<AIBehaviour>().SetAIMode(modeToChangeTo);

    }
    
    public void SetSelectedPlayer()
    {
        mSelectedPlayerIndex = (int)PlayerToChangeSlider.value; // Set the player to target for player specific menu items

        // Get player name
        MatchStateManager matchMan = LevelScopeManagers.Instance.GetComponent<MatchStateManager>();

        if (matchMan != null)
        {
            List<PlayerCombatController> players = LevelScopeManagers.Instance.GetComponent<MatchStateManager>().PlayerList;

            PlayerCombatController targetPlayer = players.Find((PlayerCombatController player) => { return player.PlayerIndex == mSelectedPlayerIndex; });

            SelectedPlayerText.text = "Selected Player: " + targetPlayer.PlayerName; // Set player name

            // Update dropdowns to show current value
            CharacterSelectDropdownRef.SetValueWithoutNotify((int)targetPlayer.CharacterVisualsName);
            CPUModeDropdown.SetValueWithoutNotify((int)targetPlayer.GetComponent<AIBehaviour>().CurrAIMode);
        }
        else // probably in the main or a non-level menu, just use player index, at least for now
        {
            SelectedPlayerText.text = $"Selected Player: Player {mSelectedPlayerIndex + 1}";
        }
    }

    public void ToggleTimePaused()
    {
        LevelScopeManagers.Instance.GetComponent<DebugHotkeyManager>().ToggleTimerPaused();
    }

    public void SelectStage(int optionIndex)
    {
        mStageDataManagerObject.SetStage(StageSelectDropdown.options[optionIndex].text);

        MatchStateManager matchMan = LevelScopeManagers.Instance.GetComponent<MatchStateManager>();

        if (matchMan != null)
        {
            matchMan.ResetPlayerPositions();
        }
    }

    public void ToggleCPUModeSpecificPlayer(int playerIndex)
    {

        // Get selected player
        int targetPlayerIndex = playerIndex;

        MatchStateManager matchMan = LevelScopeManagers.Instance.GetComponent<MatchStateManager>();

        // Just return if no match manager, right now there's nothing to set if not in a match, as there's no persistent CPU behaviour that won't get set by the character select menu
        if (matchMan == null)
        {
            return;
        }

        List<PlayerCombatController> players = matchMan.PlayerList;
        PlayerCombatController targetPlayer = players.Find((PlayerCombatController player) => { return player.PlayerIndex == playerIndex; });
        if (targetPlayer == null)
        {
            print("DebugMenuFunctions:SelectCPUMode: no player of index " + targetPlayerIndex.ToString() + " could be found.");
            return;
        }
        AIBehaviour playerAIBehaviour = targetPlayer.GetComponent<AIBehaviour>();

        AIBehaviour.AIMode currAIMode = playerAIBehaviour.CurrAIMode;

        // Get new AI mode to Behaviour tree if not, or normal if not


        AIBehaviour.AIMode modeToChangeTo = currAIMode != AIBehaviour.AIMode.BehaviourTree ? AIBehaviour.AIMode.BehaviourTree : AIBehaviour.AIMode.PlayerInput;
        targetPlayer.GetComponent<AIBehaviour>().SetAIMode(modeToChangeTo);

    }
}
