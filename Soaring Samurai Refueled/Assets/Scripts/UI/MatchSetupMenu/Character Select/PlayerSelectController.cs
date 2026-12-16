using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerSelectController : MonoBehaviour
{

    [SerializeField] List<PlayerSelectSlot> PlayerSelectSlots;

    // Start is called before the first frame update
    void Start()
    {
        // For each player slot
        for (int i = 0; i < PlayerSelectSlots.Count; i++)
        {
            PlayerSelectSlot currSlot = PlayerSelectSlots[i];

            // Subscribe to recieve when the slot is selected by a player
            currSlot.RecieveNewPlayerSelect += RecievePlayerSelect;

            // Give the slot it's index and trigger any other needed initialization
            currSlot.InitializePlayerSlot(i);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void RecievePlayerSelect(int playerIndex, int positionInSpawnOrder)
    {
        // Unselect the player from another slot if they have one selected
        for (int i = 0; i < PlayerSelectSlots.Count; i++)
        {
            // Skip the new slot we're selecting
            if (i == positionInSpawnOrder)
            {
                continue;
            }

            PlayerSelectSlot currSlot = PlayerSelectSlots[i];
            
            if (currSlot.OccupyingPlayerIndex == playerIndex)
            {
                currSlot.SetToCPU();
            }
            // Subscribe to recieve when the slot is selected by a player
            currSlot.RecieveNewPlayerSelect += RecievePlayerSelect;

            // Give the slot it's index and trigger any other needed initialization
            currSlot.InitializePlayerSlot(i);

        }

        // Save player spawn order to be carried into the match
        PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().SetPlayerSpawnOrder(playerIndex, positionInSpawnOrder);

        // Set up player slot based on the selected player
        PlayerSelectSlots[positionInSpawnOrder].SetPlayerName($"Player {playerIndex + 1}");

        // TODO: grab default player profile
    }

    public void StartMatch()
    {
        SceneManager.LoadScene(PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().GetMatchSceneName());
    }
}
