using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerSelectSlot : MonoBehaviour
{
    public Button SlotSelectButton;
    public TextMeshProUGUI PlayerNameText;

    // Event with 1st param being the player index, and the 2nd param being the spawn order of the slot they selected
    public Action<int, int > RecieveNewPlayerSelect;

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
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void InitializePlayerSlot(int spawnOrderIndexToRepresent)
    {
        mPlayerSpawnOrderSlot = spawnOrderIndexToRepresent;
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

        // Tell the subscribed controller that this slot has been selected, for the given player
        RecieveNewPlayerSelect?.Invoke(mOccupyingPlayerIndex, mPlayerSpawnOrderSlot);
    }

}
