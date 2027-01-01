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
        public Vector2 Sensitivity = Vector2.one;
    }
    // References ////////////////////////////////////////////////
    [SerializeField] Image CursorImage;
    [SerializeField] TextMeshProUGUI PlayerNumberText;


    [SerializeField] int mPlayerIndex = -1;
    bool mInitialized = false;
    PlayerInput mPlayerInputComp;
    Vector2 mLastCursorPos = Vector2.zero;
    Mouse mVirtualMouse;
    MouseState mScratchMouseState = new MouseState();
    [SerializeField] VirtualMouseInput mVirtualMouseInput;
    [SerializeField] RectTransform mParentCanvasRect;

    [SerializeField] SensitivitySetting GamepadSensitivity;
    [SerializeField] InputAction mInputAction;
    [SerializeField] InputActionAsset mTempUIInputMap;
    // Private variables //////////////////////////////////////////
    // Start is called before the first frame update
    void Start()
    {
        //if (mPlayerIndex >= 0)
        //{
        //    InitializeWithPlayerIndex(mPlayerIndex);
        //}

        mVirtualMouseInput = GetComponent<VirtualMouseInput>();
        mVirtualMouse = mVirtualMouseInput.virtualMouse;

    }

    private void OnDisable()
    {
        //mPlayerInputComp.user.UnpairDevice(mVirtualMouse);

        //InputSystem.RemoveDevice(mVirtualMouse);

        //mVirtualMouse = null;
    }
    // Update is called once per frame
    void Update()
    {
        // Scale cursor so that it works at any resolution ratio
        CursorImage.transform.localScale = Vector3.one * 1.0f / mParentCanvasRect.localScale.x;
    }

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
        // Clamp within the screen
        Vector2 virtualMousePosition = mVirtualMouse.position.value;
        virtualMousePosition.x = Mathf.Clamp(virtualMousePosition.x, 0.0f, Screen.width);
        virtualMousePosition.y = Mathf.Clamp(virtualMousePosition.y, 0.0f, Screen.height);

        InputState.Change(mVirtualMouse.position, virtualMousePosition);
        //Vector2 mouseMovementDelta = GetMousePositionDelta();

        //Vector3 currPosition = gameObject.transform.position;
        //Vector3 deltaAsVector3 = new Vector3(mouseMovementDelta.x, mouseMovementDelta.y, 0.0f);
        //gameObject.transform.position = currPosition + deltaAsVector3;

        //Vector2 currVirtualCursorPosition = mVirtualMouse.position.value;
        //Vector2 newVirtualCursorPosition = currVirtualCursorPosition + mouseMovementDelta;
        //InputState.Change(mVirtualMouse.position, newVirtualCursorPosition);

        //gameObject.GetComponent<RectTransform>().anchoredPosition = newVirtualCursorPosition;
    }

    private void LateUpdate()
    {
        
    }

    // Private helpers //////////////////////////////////////////////
    Vector2 GetMousePositionDelta()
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
            currMouseDelta += representedGamepad.leftStick.value * GamepadSensitivity.Sensitivity * Time.deltaTime;
        }


        return currMouseDelta;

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

        if (mVirtualMouse == null)
        {
            //mVirtualMouse = (Mouse)InputSystem.AddDevice("VirtualMouse");
            //mVirtualMouse = GetComponentInParent<VirtualMouseInput>().virtualMouse;
            //InputUser.PerformPairingWithDevice(mVirtualMouse, targetPlayerInput.user);
            //targetPlayerInput.uiInputModule = FindFirstObjectByType<InputSystemUIInputModule>();
            //InputAction clickAction = targetPlayerInput.actions.FindAction("MenuSelect");
            //clickAction.started += ApplyMouseClick;
            //clickAction.canceled += ApplyMouseRelease;

            //mInputAction = mTempUIInputMap.FindAction("MenuSelect");

            //InputState.Change(mVirtualMouse.position, gameObject.GetComponent<RectTransform>().anchoredPosition);
        }
        ;
        mPlayerInputComp = targetPlayerInput;

        PlayerNumberText.text = $"P{mPlayerIndex + 1}";

        mInitialized = true;
    }

    public void SetParentCanvas(RectTransform parentCanvas)
    {
        mParentCanvasRect = parentCanvas;
    }

    // PrivateHelpers
    void ApplyMouseClick(InputAction.CallbackContext context)
    {
        mVirtualMouse.CopyState<MouseState>(out mScratchMouseState);
        mScratchMouseState.WithButton(MouseButton.Left, true);
        InputState.Change(mVirtualMouse, mScratchMouseState);

        //mInputAction.
    }

    void ApplyMouseRelease(InputAction.CallbackContext context)
    {
        mVirtualMouse.CopyState<MouseState>(out mScratchMouseState);
        mScratchMouseState.WithButton(MouseButton.Left, false);
        InputState.Change(mVirtualMouse, mScratchMouseState);
    }
}
