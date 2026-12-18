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
    public Image PlayerImage;

    // Event with 1st param being the player index, and the 2nd param being the spawn order of the slot they selected
    public Action<int, int > RecieveNewPlayerSelect;
    public Action<int, CharacterDataManager.Characters> RecieveColorSelect;

    // private variables
    private int mPlayerSpawnOrderSlot = -1;

    private int mOccupyingPlayerIndex = -1;

    [SerializeField] private string PlayerNamePrefix = "Combatant: ";
    [SerializeField] private Color EmptyColor = Color.black;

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

        int defaultCharacterIndex = 0;

        ColorToggle.InitializeWithItems(characterColorOptions, defaultCharacterIndex);

        SetDisplayedPlayerColor(true, PersistentScopeManagers.Instance.GetComponent<CharacterDataManager>().GetCharacterByIndex(defaultCharacterIndex));
    }

    public void ClearColorOptions()
    {
        List<string> blankColorList = new List<string>(){
            "Empty Color"
        };

        ColorToggle.InitializeWithItems(blankColorList, 0);

        SetDisplayedPlayerColor(false);
    }

    public void SetCurrentCharacterColorWithoutNotify(CharacterDataManager.Characters colorToUse)
    {
        int indexOfDesiredColor = PersistentScopeManagers.Instance.GetComponent<CharacterDataManager>().GetIndexOfCharacter(colorToUse);

        SetDisplayedPlayerColor(true, colorToUse); // Set the color on the player slot in the menu

        ColorToggle.SetSelectedItemWithoutNotify(indexOfDesiredColor); // Set the color in the toggle text box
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

        SetDisplayedPlayerColor(true, characterToSet); // Set image in player slot in menu
    }

    // Private Helpers
    void SetDisplayedPlayerColor(bool haveColorEnabled, CharacterDataManager.Characters colorToUse = CharacterDataManager.Characters.BluePlayer)
    {
        if (haveColorEnabled == false)
        {
            PlayerImage.color = EmptyColor; // Black out the character to show it as empty
            PlayerImage.material = null; // Remove any material that was used before
            //PlayerImage.SetMaterialDirty();



            return;
        }

        CharacterVisuals.CharacterVisualData visualsForColor = PersistentScopeManagers.Instance.GetComponent<CharacterDataManager>().GetCharactersData(colorToUse);
        PlayerImage.color = Color.white; // Set color to white, for no overlaid color
        //PlayerImage.
        // Use the material from the character visuals to display the character color. TODO: Change this out for setting the material on an actual idling spawned player that shows in the menu
        PlayerImage.material = visualsForColor.PlayerColorsMaterial;
        //PlayerImage.SetMaterialDirty();

    }
}
