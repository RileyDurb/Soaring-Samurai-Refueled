using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Users;
using UnityEngine.UI;

public class PlayerCursor : MonoBehaviour
{
    [System.Serializable]
    public class SensitivitySetting
    {
        public float Sensitivity = 500.0f;
    }
    // References ////////////////////////////////////////////////
    // Cursor
    [SerializeField] Image CursorImage;
    [SerializeField] RectTransform CursorTransform;
    [SerializeField] TextMeshProUGUI PlayerNumberText;

    // Outside references
    RectTransform ParentCanvasRect;
    [SerializeField] Canvas ParentCanvasComp;

    // Settings
    [SerializeField] SensitivitySetting GamepadSensitivity;
    [SerializeField] SensitivitySetting MouseSensitivity;
    //[SerializeField] InputAction mInputAction;
    //[SerializeField] InputActionAsset mTempUIInputMap;

    Mouse mVirtualMouse;


    // Player input
    [SerializeField] int mPlayerIndex = -1;
    PlayerInput mPlayerInputComp;
    bool mInitialized = false;

    //[SerializeField] VirtualMouseInput mVirtualMouseInput;
    // State variables
    Vector2 mLastCursorPos = Vector2.zero;
    MouseState mScratchMouseState = new MouseState();
    bool mLastMouseDown = false;

    // Private variables //////////////////////////////////////////
    // Start is called before the first frame update
    void Start()
    {
        //if (mPlayerIndex >= 0)
        //{
        //    InitializeWithPlayerIndex(mPlayerIndex);
        //}

        //mVirtualMouseInput = GetComponent<VirtualMouseInput>();
        //mVirtualMouse = mVirtualMouseInput.virtualMouse;

    }


    private void OnDisable()
    {
        if (mPlayerInputComp != null)
        {
            mPlayerInputComp.user.UnpairDevice(mVirtualMouse);
        }

        InputSystem.onAfterUpdate -= UpdateMotion;

        InputSystem.RemoveDevice(mVirtualMouse);

        mVirtualMouse = null;
    }

    //private void OnDestroy()
    //{
    //    if (mPlayerInputComp != null)
    //    {
    //        mPlayerInputComp.user.UnpairDevice(mVirtualMouse);
    //    }

    //    InputSystem.onAfterUpdate -= UpdateMotion;

    //    InputSystem.RemoveDevice(mVirtualMouse);

    //    mVirtualMouse = null;
    //}


    private void FixedUpdate()
    {
        if (mPlayerIndex < 0) // Don't do anything if not initialized
        {
            return;
        }

        if (mInitialized == false)
        {
            if (PlayerInputManager.instance.playerCount > mPlayerIndex)
            {
                InitializeWithPlayerIndex(mPlayerIndex);
            }
            else // Skip update until our player exists
            {
                return;
            }
        }


    }

    public void InitializeWithPlayerIndex(int playerIndex)
    {
        mPlayerIndex = playerIndex;

        PlayerInput targetPlayerInput = PlayerInput.GetPlayerByIndex(mPlayerIndex);

        if (targetPlayerInput == null)
        {
            print($"PlayerCursor:InitializeWithPlayerIndex: No player input of selected player index {playerIndex} exists");
            return;
        }

        mPlayerInputComp = targetPlayerInput;

        if (mVirtualMouse == null)
        {
            mVirtualMouse = (Mouse)InputSystem.AddDevice("VirtualMouse");

        }
        else if (!mVirtualMouse.added)
        {
            InputSystem.AddDevice(mVirtualMouse);
        }
        InputUser.PerformPairingWithDevice(mVirtualMouse, targetPlayerInput.user);
        //mVirtualMouseInput.stickAction = new InputActionProperty(targetPlayerInput.actions.FindAction("Navigate"));
        //targetPlayerInput.uiInputModule = FindFirstObjectByType<InputSystemUIInputModule>();
        //InputAction clickAction = targetPlayerInput.actions.FindAction("MenuSelect");
        //clickAction.started += ApplyMouseClick;
        //clickAction.canceled += ApplyMouseRelease;

        if (CursorTransform != null)
        {
            Vector2 mouseStartingPos = CursorTransform.anchoredPosition + new Vector2(Screen.width / 2, Screen.height / 2);
            InputState.Change(mVirtualMouse.position, mouseStartingPos);
            
        }

        //mInputAction = mTempUIInputMap.FindAction("MenuSelect");

        //InputState.Change(mVirtualMouse.position, gameObject.GetComponent<RectTransform>().anchoredPosition);
        InputSystem.onAfterUpdate += ()=> { UpdateMotion(); };

        // Set up visual info
        PlayerNumberText.text = $"P{mPlayerIndex + 1}";

        mInitialized = true;
    }
        

    public void SetParentCanvas(Canvas parentCanvasComp)
    {
        ParentCanvasRect = parentCanvasComp.GetComponent<RectTransform>();
        ParentCanvasComp = parentCanvasComp;
    }

    public void UpdateMotion()
    {
        if (mVirtualMouse == null)
        {
            return;
        }


        Vector2 mouseMovementDelta = GetScaledMousePositionDelta();


        Vector2 currVirtualCursorPosition = mVirtualMouse.position.value;
        Vector2 newVirtualCursorPosition = currVirtualCursorPosition + mouseMovementDelta;


        // Clamp within the screen
        newVirtualCursorPosition.x = Mathf.Clamp(newVirtualCursorPosition.x, 0.0f, Screen.width);
        newVirtualCursorPosition.y = Mathf.Clamp(newVirtualCursorPosition.y, 0.0f, Screen.height);

        // Update virtual cursor position
        InputState.Change(mVirtualMouse.position, newVirtualCursorPosition);
        InputState.Change(mVirtualMouse.delta, mouseMovementDelta);

        // Update the image position
        SetAnchoredCursorImagePosition(newVirtualCursorPosition);


        bool currentlyLeftClicking = false;
        Gamepad representedGamepad = mPlayerInputComp.GetDevice<Gamepad>();

        if (representedGamepad != null)
        {
            currentlyLeftClicking = representedGamepad.aButton.isPressed;
        }

        Keyboard representedKeyboard = mPlayerInputComp.GetDevice<Keyboard>();
        if (currentlyLeftClicking == false && representedKeyboard != null)
        {
            currentlyLeftClicking = representedKeyboard.enterKey.isPressed;
        }


        if (mLastMouseDown != currentlyLeftClicking)
        {
            mVirtualMouse.CopyState<MouseState>(out mScratchMouseState);
            mScratchMouseState.WithButton(MouseButton.Left, currentlyLeftClicking);
            InputState.Change(mVirtualMouse, mScratchMouseState);
            mLastMouseDown = currentlyLeftClicking;
        }


    }
    // PrivateHelpers ////////////////////////////////////////////////////////////////////////////

    Vector2 GetScaledMousePositionDelta()
    {

        Vector2 currMouseDelta = Vector2.zero;
        //Inout
        Mouse representedMouse = mPlayerInputComp.GetDevice<Mouse>();

        if (representedMouse != null)
        {
            if (mLastCursorPos == Vector2.zero)
            {
                mLastCursorPos = representedMouse.position.value;
            }

            currMouseDelta = representedMouse.delta.value;
        }

        Gamepad representedGamepad = mPlayerInputComp.GetDevice<Gamepad>();

        if (representedGamepad != null)
        {
            currMouseDelta += representedGamepad.leftStick.value * (GamepadSensitivity.Sensitivity * Time.unscaledDeltaTime);
        }


        Keyboard representedKeyboard = mPlayerInputComp.GetDevice<Keyboard>();
        if (representedKeyboard != null)
        {
            Vector2 keyboardDirectionalInput = Vector2.zero;
            keyboardDirectionalInput.x = representedKeyboard.dKey.value + -representedKeyboard.aKey.value;
            keyboardDirectionalInput.y = representedKeyboard.wKey.value + -representedKeyboard.sKey.value;

            keyboardDirectionalInput.Normalize(); // Normalize so speed is the same in diagonals as it is in the cardinal directions

            currMouseDelta += keyboardDirectionalInput * MouseSensitivity.Sensitivity * Time.unscaledDeltaTime;
        }


        return currMouseDelta;

    }
    

    private void SetAnchoredCursorImagePosition(Vector2 cursorPosition)
    {
        // Update cursor object with image position
        gameObject.GetComponent<RectTransform>().anchoredPosition = cursorPosition;

        // Scale cursor so that it works at any resolution ratio
        CursorImage.transform.localScale = Vector3.one * 1.0f / ParentCanvasRect.localScale.x;

        //Vector2 anchoredPosition;
        //RectTransformUtility.ScreenPointToLocalPointInRectangle(ParentCanvasRect,
        //    cursorPosition, ParentCanvasComp.renderMode == RenderMode.ScreenSpaceOverlay ? null : ParentCanvasComp.worldCamera,
        //    out anchoredPosition);

        //CursorTransform.anchoredPosition = anchoredPosition;
    }


    private void ApplyMouseClick(InputAction.CallbackContext context)
    {
        mVirtualMouse.CopyState<MouseState>(out mScratchMouseState);
        mScratchMouseState.WithButton(MouseButton.Left, true);
        InputState.Change(mVirtualMouse, mScratchMouseState);

        //mInputAction.
    }

    private void ApplyMouseRelease(InputAction.CallbackContext context)
    {
        mVirtualMouse.CopyState<MouseState>(out mScratchMouseState);
        mScratchMouseState.WithButton(MouseButton.Left, false);
        InputState.Change(mVirtualMouse, mScratchMouseState);
    }
}
