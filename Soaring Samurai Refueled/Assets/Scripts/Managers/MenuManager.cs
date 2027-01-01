using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class MenuManager : MonoBehaviour
{
    // Public class definitions
    public enum MenuLayers
    {
        GameplayMenu,
        PauseMenu,
        Popups,
        Cursors
    }

    // Private class definitions

    private class MenuLayer
    {
        public Stack<GameObject> mLayerItems = new Stack<GameObject>();
        public GameObject mLayerParentRef = null; // Parent to instantiate it's objects onto
        public List<int> mAdditiveLevelCounts = new List<int>();
    }

    [System.Serializable]
    private class UILayerSettings
    {
        public MenuLayers LayerToApplyTo;
        public Vector2 AnchorMin;
        public Vector2 AnchorMax;
        public Vector2 Pivot;
    }


    //private class FocusedObjectPackage
    //{
    //    public FocusedObjectPackage(GameObject focusedObject, GameObject parentMenuItem)
    //    {
    //        FocusedObject = focusedObject;
    //        ParentMenuItem = parentMenuItem;
    //    }
    //    public GameObject FocusedObject;
    //    public GameObject ParentMenuItem;
    //}

    [SerializeField] List<UILayerSettings> LayerSettings;

    List<MenuLayer> mMenuLayers = new List<MenuLayer>();

    int mNumUIItems = 0;
    [SerializeField] bool mUseDebugNames = false;

    // References
    GameObject mCanvasRef;
    EventSystem mCurrEventSystem;

    Stack<GameObject> mLastFocusedObjects = new Stack<GameObject>();


    // Start is called before the first frame update
    void Awake()
    {
        // Save a reference to the canvas to put UI on to
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        if (canvases.Length <= 0)
        {
            print("MenuManager:Start: No canvas could be found, make sure one is in the scene so we can place menus onto it. Or, remove this menu manager if you don't want menus");
            return;
        }
        else
        {
            mCanvasRef = canvases[0].gameObject;
        }

        Transform currParentObjectTransform = null;

        // Creates a stack for each level of the menu
        foreach (MenuLayers layer in Enum.GetValues(typeof(MenuLayers)))
        {
            // Creates a new layer
            MenuLayer newLayer = new MenuLayer();
            mMenuLayers.Add(newLayer);

            // Finds the parent under the canvas to put all ui on this layer on, or creates a parent if one doesn't exist
            string layerParentName = layer.ToString() + "Parent";
            currParentObjectTransform = mCanvasRef.transform.Find(layerParentName);

            if (currParentObjectTransform != null)
            {
                newLayer.mLayerParentRef = currParentObjectTransform.gameObject;
            }
            else
            {
                // Creates a new object under the canvas to be the parent of the layer that we just created
                newLayer.mLayerParentRef = new GameObject(layerParentName, typeof(RectTransform));
                newLayer.mLayerParentRef.transform.SetParent(mCanvasRef.transform, false);
            }

            // Apply layer settings if any
            UILayerSettings layerSettings = LayerSettings.Find((UILayerSettings settings) => { return settings.LayerToApplyTo == layer; });
            if (layerSettings != null)
            {
                RectTransform layerTransform = newLayer.mLayerParentRef.GetComponent<RectTransform>();
                layerTransform.anchorMin = layerSettings.AnchorMin;
                layerTransform.anchorMax = layerSettings.AnchorMax;
                layerTransform.pivot = layerSettings.Pivot;
            }
        }


        mCurrEventSystem = EventSystem.current;

    }

    // Helper functions ///////////////////////////////////////////////////////////////////////////////////////////////////

    // Creates an object from the given prefab, and puts it as the front of the menu layer
    public GameObject PushItem(MenuLayers layer, GameObject uiPrefabToUse, bool additiveToTopLayer = false, bool trackLastFocusedItem = true)
    {
        if (trackLastFocusedItem)
        {
            mLastFocusedObjects.Push(mCurrEventSystem.currentSelectedGameObject);
        }

        mNumUIItems++;

        GameObject newUIObject = null;
        if (uiPrefabToUse.activeInHierarchy == false)
        {
            // Spawms the new object as a child of the menu layer parent
            newUIObject = Instantiate(uiPrefabToUse, mMenuLayers[(int)layer].mLayerParentRef.transform);
            if (mUseDebugNames)
            {
                newUIObject.name = newUIObject.name + "UI " + mNumUIItems.ToString();
            }
        }
        else // Just reparents ui
        {
            newUIObject = uiPrefabToUse;
            uiPrefabToUse.transform.SetParent(mMenuLayers[(int)layer].mLayerParentRef.transform);

            if (mUseDebugNames)
            {
                uiPrefabToUse.name = uiPrefabToUse.name + "UI " + mNumUIItems.ToString();
            }
        }


            // Handles adding an additive item to the current level, or moving past the current level and hiding everything in the previous one
            List<int> additiveCounts = mMenuLayers[(int)layer].mAdditiveLevelCounts;
        if (additiveToTopLayer == true)
        {
            if (additiveCounts.Count == 0)
            {
                additiveCounts.Add(1);
            }
            else
            {
                additiveCounts[additiveCounts.Count - 1]++; // Increments the count of the number of additive items for this level in the layer
            }
        }
        else
        {
            // Hide previous top layer if any
            if (mMenuLayers[(int)layer].mLayerItems.Count > 0)
            {
                for (int i = additiveCounts[additiveCounts.Count - 1]; i > 0; i--) // For however many items were in the previous level
                {
                    GameObject currItemToHide = mMenuLayers[(int)layer].mLayerItems.ElementAt(i - 1);
                    currItemToHide.SetActive(false);
                }
            }

            mMenuLayers[(int)layer].mAdditiveLevelCounts.Add(1); // Add an empty additive count for this new level

        }

        // Adds new UI item to the layer
     mMenuLayers[(int)layer].mLayerItems.Push(newUIObject);

        InteractableMenuPage interactionInfo = newUIObject.GetComponent<InteractableMenuPage>();
        if (interactionInfo == null)
        {
            //print("MenuManager:Push Item: Newly pushed object " + newUIObject.name + " does not have an interactableMenuPage component, cannot focus on a particular element for controller navigation. Reccomend adding one unless there are no interactable elements on the page");
        }
        else
        {
            mCurrEventSystem.SetSelectedGameObject(interactionInfo.FirstItemToFocus);
        }


        return newUIObject;
    }


    // Removes and destroys top level of the UI layer
    public void PopItem(MenuLayers layer, bool restoreLastFocusedItem = true)
    {
        List<int> additiveCounts = mMenuLayers[(int)layer].mAdditiveLevelCounts;

        if (additiveCounts.Count > 0)
        {
            // For all the UI elements added in the current top level
            for (int i = additiveCounts[additiveCounts.Count - 1]; i > 0; i--)
            {
                // Destroys and removes the current UI item
                GameObject currTopItem = mMenuLayers[(int)layer].mLayerItems.Peek();

                mMenuLayers[(int)layer].mLayerItems.Pop();

                Destroy(currTopItem);

                mNumUIItems--; // Update number of UI items
            }
        }
        else // Just removes the top item
        {
            GameObject currTopItem = mMenuLayers[(int)layer].mLayerItems.Pop();

            Destroy(currTopItem);

            mNumUIItems--; // Update number of UI items
        }

        if (additiveCounts.Count > 0) // If any additive counts
        {
            additiveCounts.RemoveAt(additiveCounts.Count - 1); // Removes the additive count for this level
        }

        bool nextInteractableFound = false;

        // Restore last focused item if any
        if (restoreLastFocusedItem)
        {
            if (mLastFocusedObjects.Count > 0)
            {
                GameObject objectToFocus = mLastFocusedObjects.Peek();

                mCurrEventSystem.SetSelectedGameObject(objectToFocus);
                mLastFocusedObjects.Pop();

                nextInteractableFound = true;
            }
        }
        // Activate new top level if any
        if (mMenuLayers[(int)layer].mLayerItems.Count > 0)
        {
            int numItemsInCurrentLevel = additiveCounts[additiveCounts.Count - 1];

            for (int i = additiveCounts[additiveCounts.Count - 1]; i > 0; i--) // For however many items were in the previous level
            {
                GameObject currItemToShow = mMenuLayers[(int)layer].mLayerItems.ElementAt(i - 1);
                currItemToShow.SetActive(true);

                // If this is the top item
                if (i == additiveCounts[additiveCounts.Count - 1])
                {
                    // try to activate any interactable element if we don't have a last item to restore
                    if (nextInteractableFound == false)
                    {
                        InteractableMenuPage interactionInfo = currItemToShow.GetComponent<InteractableMenuPage>();
                        if (interactionInfo == null)
                        {
                            //print("MenuManager:Pop Item: Newly visible object " + currItemToShow.name + " does not have an interactableMenuPage component, cannot focus on a particular element for controller navigation. Reccomend adding one unless there are no interactable elements on the page");
                        }
                        else
                        {
                            mCurrEventSystem.SetSelectedGameObject(interactionInfo.FirstItemToFocus);
                            nextInteractableFound = true;
                        }
                    }
                }
            }
        }

        if (nextInteractableFound == false) // if no new item exists, focus the next highest item
        {
            for (int i = mMenuLayers.Count - 1; i >= 0; i--)
            {
                if (mMenuLayers[i].mLayerItems.Count > 0)
                {
                    MenuLayer currMenuLayer = mMenuLayers[i];

                    InteractableMenuPage interactionInfo = currMenuLayer.mLayerItems.ElementAt(0).GetComponent<InteractableMenuPage>();
                    if (interactionInfo != null)
                    {
                        mCurrEventSystem.SetSelectedGameObject(interactionInfo.FirstItemToFocus);
                        break;

                    }
                }
            }
        }
    }


    public int NumItemsInLayer(MenuLayers layer)
    {
        return mMenuLayers[(int)layer].mLayerItems.Count;
    }


    // Public usage functions ///////////////////////////////////////////////////////////////////////////////////////////


    // Creates an UI object from the given prefab. By default, puts it in the front of the menu layer
    public GameObject PushGameplayMenu(GameObject uiPrefabToUse, bool addToCurrentLayerLevel = false)
    {
        return PushItem(MenuLayers.GameplayMenu, uiPrefabToUse, addToCurrentLayerLevel);
    }

    // Creates an UI object from the given prefab. By default, puts it in the front of the menu layer
    public GameObject PushPauseMenu(GameObject uiPrefabToUse, bool addToCurrentLayerLevel = false)
    {
        return PushItem(MenuLayers.PauseMenu, uiPrefabToUse, addToCurrentLayerLevel);
    }

    // Creates an UI object from the given prefab. By default, puts it in the front of the menu layer
    public GameObject PushCursor(GameObject uiPrefabToUse, bool addToCurrentLayerLevel = true)
    {
        return PushItem(MenuLayers.Cursors, uiPrefabToUse, addToCurrentLayerLevel);
    }



    // Removes and destroys top item on the menu layer
    public void PopGameplayMenu()
    {
        PopItem(MenuLayers.GameplayMenu);
    }
    // Removes and destroys top item on the menu layer
    public void PopPauseMenu()
    {
        PopItem(MenuLayers.PauseMenu);
    }

    public void PopCursor()
    {
        PopItem(MenuLayers.Cursors);
    }

    // Creates an UI object from the given prefab. By default, puts it above the current top layer and hides the previous top
    public GameObject PushPopup(GameObject controlsPrefabToUse, bool addToCurrentLayerLevel = false)
    {
        return PushItem(MenuLayers.Popups, controlsPrefabToUse, addToCurrentLayerLevel);
    }

    public void PopPopup()
    {
        PopItem(MenuLayers.Popups);
    }

    // Returns number of items in the menu layer
    public int NumItemsInPauseMenu()
    {
        return NumItemsInLayer(MenuLayers.PauseMenu);
    }

    public GameObject GetParentCanvas()
    {
        return mCanvasRef;
    }


}
