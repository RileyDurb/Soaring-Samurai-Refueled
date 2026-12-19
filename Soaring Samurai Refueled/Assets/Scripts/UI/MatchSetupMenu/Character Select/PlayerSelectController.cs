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

            currSlot.ClearColorOptions();

            currSlot.ClearPlayerOptions();
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }


    public void StartMatch()
    {
        SceneManager.LoadScene(PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().GetMatchSceneName());
    }

    // Event subscriptions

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
                currSlot.ClearColorOptions();
                currSlot.RecieveColorSelect -= RecieveColorChange;
                currSlot.RecieveProfileSelect -= RecieveProfileSelect;

                // Save that this position is now a cpu
                PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().SetPlayerSpawnOrder(-1, i);
            }

        }

        // Save player spawn order to be carried into the match
        PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().SetPlayerSpawnOrder(playerIndex, positionInSpawnOrder);

        PlayerSelectSlot selectedSlot = PlayerSelectSlots[positionInSpawnOrder];


        selectedSlot.RecieveColorSelect += RecieveColorChange;

        selectedSlot.RecieveProfileSelect += RecieveProfileSelect;

        // Set up player slot based on the selected player
        selectedSlot.SetPlayerProfile(0);


        // TODO: grab default player profile
    }

    public void RecieveColorChange(int playerIndex, CharacterDataManager.Characters newColor)
    {
        PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().SetCharacterForPlayer(playerIndex, newColor);
    }

    public void RecieveProfileSelect(int playerIndex, int profileIndex, string profileName)
    {
        // Set the player profile, labeling it as the default profile if we're only selecting the first profile index, which is the default profile name with no controls selected
        PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().SetProfileForPlayer(playerIndex, profileName, profileIndex == 0 ? true : false);
    }
}
