using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ToggleBar : MonoBehaviour
{
    // Public events //////////////////////////////////////
    public Action<int, ToggleBar> OnMoveLeft;
    public Action<int, ToggleBar> OnMoveRight;
    public Action<int, ToggleBar> OnValueChange;

    // Private variables //////////////////////////////////

    // References
    [SerializeField] Button LeftButton;
    [SerializeField] Button RightButton;
    [SerializeField] TextMeshProUGUI SelectedItemText;

    // Settngs
    [SerializeField] bool WrapWhenReachingEnd = true;

    List<string> mItems = new List<string>() { "Empty Color" };

    // State variables
    int mCurrSelectedItemIndex = -1;

    private void Awake()
    {
        LeftButton.interactable = false;
        RightButton.interactable = false;
    }
    // Start is called before the first frame update
    void Start()
    {
        LeftButton.onClick.AddListener(() => { HandleMoveLeft(); });
        RightButton.onClick.AddListener(() => { HandleMoveRight(); });
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    // Public interface
    public void InitializeWithItems(List<string> itemsToSelectAmoung, int firstSelectedIndex = 0)
    {
        if (itemsToSelectAmoung.Count == 0)
        {
            print("ToggleBar:InitializeWithItems: given empty list to initialize with");
            return;
        }

        mItems = itemsToSelectAmoung;

        mCurrSelectedItemIndex = firstSelectedIndex;

        if (itemsToSelectAmoung.Count > 1)
        {
            LeftButton.interactable = true;
            RightButton.interactable = true;
        }
        else
        {
            LeftButton.interactable = false;
            RightButton.interactable = false;
        }


            SelectedItemText.text = mItems[mCurrSelectedItemIndex]; // Update text
    }

    public void SetSelectedItemWithoutNotify(int indexToSelect)
    {
        mCurrSelectedItemIndex = indexToSelect;

        SelectedItemText.text = mItems[mCurrSelectedItemIndex]; // Update text
    }

    // Private helpers ////////////////////////////////////////////////////////////
    private void HandleMoveLeft()
    {
        mCurrSelectedItemIndex--;
        if (mCurrSelectedItemIndex < 0)
        {
            if (WrapWhenReachingEnd)
            {
                mCurrSelectedItemIndex = mItems.Count - 1;
            }
            else
            {
                mCurrSelectedItemIndex = 0;
                return; // Don't continue as the value didn't change
            }
        }


        OnMoveLeft?.Invoke(mCurrSelectedItemIndex, this);
        OnValueChange?.Invoke(mCurrSelectedItemIndex, this);

        SelectedItemText.text = mItems[mCurrSelectedItemIndex]; // Update text
    }

    private void HandleMoveRight()
    {
        mCurrSelectedItemIndex++;
        if (mCurrSelectedItemIndex >= mItems.Count)
        {
            if (WrapWhenReachingEnd)
            {
                mCurrSelectedItemIndex = 0;
            }
            else
            {
                mCurrSelectedItemIndex = mItems.Count - 1;
                return; // Don't continue as value didn't change
            }
        }


        OnMoveRight?.Invoke(mCurrSelectedItemIndex, this);
        OnValueChange?.Invoke(mCurrSelectedItemIndex, this);

        SelectedItemText.text = mItems[mCurrSelectedItemIndex]; // Update text
    }


}
