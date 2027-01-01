using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class CursorManager : MonoBehaviour
{
    //public class SpawnedCursorPackage
    //{
    //    Player
    //}

    [SerializeField] GameObject CursorPrefab;
    [SerializeField] MenuManager.MenuLayers UILayerForCursors = MenuManager.MenuLayers.GameplayMenu;
    //MenuManager.MenuLayers

    Dictionary<int, PlayerCursor> mSpawnedPlayerCursors = new Dictionary<int, PlayerCursor>();

    //private void OnEnable()
    //{
    //    PlayerInputManager.instance.onPlayerJoined += ActivatePlayerCursor;
    //    PlayerInputManager.instance.onPlayerLeft += DeactivatePlayerCursor;
    //}
    // Start is called before the first frame update
    void Start()
    {
        //StartCoroutine(InitializeCursors());
        PlayerInputManager.instance.onPlayerJoined += ActivatePlayerCursor;
        PlayerInputManager.instance.onPlayerLeft += DeactivatePlayerCursor;

        if (PlayerInputManager.instance.playerCount > 0)
        {
            // Spawn a cursor for each player
            for (int i = 0; i < PlayerInputManager.instance.playerCount; i++)
            {
                PlayerInput currPlayerInput = PlayerInput.GetPlayerByIndex(i);
                ActivatePlayerCursor(currPlayerInput);
            }
        }
    }

    private void OnDisable()
    {
        if (PlayerInputManager.instance != null)
        {
            PlayerInputManager.instance.onPlayerJoined -= ActivatePlayerCursor;
            PlayerInputManager.instance.onPlayerLeft -= DeactivatePlayerCursor;
        }
    }

    // Update is called once per frame
    void Update()
    {
        //print($"CurrPlayerCount: {PlayerInputManager.instance.playerCount}");
        if (Keyboard.current.leftBracketKey.wasReleasedThisFrame)    
        {
            InitializeCursors();
        }
    }

    public IEnumerator InitializeCursorsAfterWait()
    {
        yield return new WaitForFixedUpdate();
        InitializeCursors();
    }

    void InitializeCursors()
    {

        if (PlayerInputManager.instance.playerCount > 0)
        {
            // Spawn a cursor for each player
            for (int i = 0; i < PlayerInputManager.instance.playerCount; i++)
            {
                PlayerInput currPlayerInput = PlayerInput.GetPlayerByIndex(i);
                ActivatePlayerCursor(currPlayerInput);
            }
        }
    }
    void ActivatePlayerCursor(PlayerInput newPlayerInputComp)
    {
        PlayerCursor playerCursorComp;
        if (mSpawnedPlayerCursors.ContainsKey(newPlayerInputComp.playerIndex) == false)
        {
            GameObject cursorObject = LevelScopeManagers.Instance.GetComponent<MenuManager>().PushCursor(CursorPrefab, true);
            playerCursorComp = cursorObject.GetComponent<PlayerCursor>();

            if (playerCursorComp == null)
            {
                print($"CursorManager:ActivatePlayerCursor: No player cursor component attched to cursor object named {cursorObject.name}");
                return;
            }

            mSpawnedPlayerCursors.Add(newPlayerInputComp.playerIndex, playerCursorComp);
        }
        else
        {
            playerCursorComp = mSpawnedPlayerCursors[newPlayerInputComp.playerIndex];
            playerCursorComp.gameObject.SetActive(true);
        }

        // Initialize the cursor
        playerCursorComp.InitializeWithPlayerIndex(newPlayerInputComp.playerIndex);

        // Set the parent canvas so it can scale itself properly with the resolution
        playerCursorComp.SetParentCanvas(LevelScopeManagers.Instance.GetComponent<MenuManager>().GetParentCanvas().GetComponent<RectTransform>());
    }

    void DeactivatePlayerCursor(PlayerInput newPlayerInputComp)
    {
        PlayerCursor playerCursorComp;
        if (mSpawnedPlayerCursors.ContainsKey(newPlayerInputComp.playerIndex) == false)
        {
            return;
        }
        else
        {
            playerCursorComp = mSpawnedPlayerCursors[newPlayerInputComp.playerIndex];
        }

        // Set cursor to inactive
        playerCursorComp.gameObject.SetActive(false);
    }


}
