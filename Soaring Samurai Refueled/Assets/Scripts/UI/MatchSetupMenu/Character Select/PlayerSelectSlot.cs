using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerSelectSlot : MonoBehaviour
{
    public Button SlotSelectButton;
    public TextMeshProUGUI PlayerNameText;
    public ToggleBar ColorToggle;

    // Event with 1st param being the player index, and the 2nd param being the spawn order of the slot they selected
    public Action<int, int > RecieveNewPlayerSelect;
    public Action<int, CharacterDataManager.Characters> RecieveColorSelect;

    // private variables
    private int mPlayerSpawnOrderSlot = -1;

    private int mOccupyingPlayerIndex = -1;

    [SerializeField] private string PlayerNamePrefix = "Combatant: ";

    // Getters and setters
    public void SetPlayerName(string playerName)
    {
        PlayerNameText.text = PlayerNamePrefix + "\n" + playerName;
    }
    public int OccupyingPlayerIndex => mOccupyingPlayerIndex;



    // Start is called before the first frame update
    void Start()
    {
        SlotSelectButton.onClick.AddListener(() => RecievePlayerSelect(0));

        ColorToggle.OnValueChange += RecieveColorSelectFromToggleBar;

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void InitializePlayerSlot(int spawnOrderIndexToRepresent)
    {
        mPlayerSpawnOrderSlot = spawnOrderIndexToRepresent;
    }

    public void FindColorOptions()
    {
        List<string> characterColorOptions = Enum.GetNames(typeof(CharacterDataManager.Characters)).ToList();

        ColorToggle.InitializeWithItems(characterColorOptions, 0);
    }

    public void ClearColorOptions()
    {
        List<string> blankColorList = new List<string>(){
            "Empty Color"
        };

        ColorToggle.InitializeWithItems(blankColorList, 0);
    }

    public void SetCurrentCharacterColor(CharacterDataManager.Characters colorToUse)
    {
        int indexOfDesiredColor = PersistentScopeManagers.Instance.GetComponent<CharacterDataManager>().GetIndexOfCharacter(colorToUse);

        ColorToggle.SetSelectedItemWithoutNotify(indexOfDesiredColor);
    }

    public void SetToCPU()
    {
        SetPlayerName("CPU");
        mOccupyingPlayerIndex = -1;
    }

    // Event subscriptions ////////////////////////////////////////////////////
    public void RecievePlayerSelect(int selectingPlayerIndex)
    {
        if (mOccupyingPlayerIndex >= 0)
        {
            return; // Alrwady occupied, don't allow selection
        }

        mOccupyingPlayerIndex = selectingPlayerIndex;

        FindColorOptions(); // Set list of color options (will pry refactor to grab the specific player's unlocked colors, or something like that, later)

        // Tell the subscribed controller that this slot has been selected, for the given player
        RecieveNewPlayerSelect?.Invoke(mOccupyingPlayerIndex, mPlayerSpawnOrderSlot);
    }

    public void RecieveColorSelectFromToggleBar(int selectedColorIndex, ToggleBar barUsed)
    {
        // Right now, just throw out cpu color selections
        if (selectedColorIndex < 0)
        {
            return;
        }

        CharacterDataManager.Characters characterToSet = PersistentScopeManagers.Instance.GetComponent<CharacterDataManager>().GetCharacterByIndex(selectedColorIndex);
        RecieveColorSelect?.Invoke(mOccupyingPlayerIndex, characterToSet);
    }

}
