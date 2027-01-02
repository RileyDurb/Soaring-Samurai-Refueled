using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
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

    ActionList mActionList = new ActionList();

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

    public void OnDestroy()
    {
        // Destroy each spawned cursor
        int numSpawnedCursors = mSpawnedPlayerCursors.Count;
        for (int i = 0; i < numSpawnedCursors;i++)
        {
            Destroy(mSpawnedPlayerCursors[i].gameObject);
            mSpawnedPlayerCursors[i] = null;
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
        mActionList.Update(Time.unscaledDeltaTime);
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
        GameObject parentCanvasObject = LevelScopeManagers.Instance.GetComponent<MenuManager>().GetParentCanvas();
        playerCursorComp.SetParentCanvas(parentCanvasObject.GetComponent<Canvas>());

        //InputAction navigateAction = newPlayerInputComp.actions.FindAction("Navigate");
        //navigateAction.Disable();
        mActionList.AddActionCallback(() => { DisableCursorBlockedActions(newPlayerInputComp); }, 1.0f);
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

        playerCursorComp = mSpawnedPlayerCursors[newPlayerInputComp.playerIndex];
        //InputAction navigateAction = newPlayerInputComp.actions.FindAction("Navigate");
        //navigateAction.Enable();

        mActionList.AddActionCallback(() => { EnableCursorBlockedActions(newPlayerInputComp); }, 1.0f);
    }

    void DisableCursorBlockedActions(PlayerInput playerInputToDisableOn)
    {
        InputAction navigateAction = playerInputToDisableOn.actions.FindAction("Navigate");
        navigateAction.Disable();

        EventSystem.current.sendNavigationEvents = false;
    }

    void EnableCursorBlockedActions(PlayerInput playerInputToEnableOn)
    {
        InputAction navigateAction = playerInputToEnableOn.actions.FindAction("Navigate");
        navigateAction.Enable();
        EventSystem.current.sendNavigationEvents = true;

    }

}
