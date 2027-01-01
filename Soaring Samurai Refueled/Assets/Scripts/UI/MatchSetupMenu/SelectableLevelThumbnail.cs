using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;


public class SelectableLevelThumbnail : MonoBehaviour, ISelectHandler, IPointerEnterHandler
{

    // Public variables
    public Action<StageDataManager.StageInfo> OnSelectedEvent;
    // Private variables

    [SerializeField] string DebugStageName;
    string mRepresentedStageName;
    StageDataManager.StageInfo mStageStats;


    [SerializeField] Image ThumbnailImage;
    [SerializeField] Button SelectionButton;


    
    // Start is called before the first frame update
    void Start()
    {
        if (mStageStats == null && DebugStageName != "")
        {
            mStageStats = PersistentScopeManagers.Instance.GetComponent<StageDataManager>().GetStageInfo(DebugStageName);

            if (mStageStats != null)
            {
                InitializeWithStageInfo(mStageStats);
            }
        }

        //SelectionButton.OnSelect(this);

        EventTrigger buttonEventTrigger = SelectionButton.GetComponent<EventTrigger>();
        if (buttonEventTrigger == null)
        {
            buttonEventTrigger = SelectionButton.gameObject.AddComponent<EventTrigger>();

        }

        // Add select event
        EventTrigger.Entry selectTrigger = new EventTrigger.Entry();


        selectTrigger.eventID = EventTriggerType.Select;
        selectTrigger.callback.AddListener((BaseEventData eventData)=>{SelectRepresentedLevel(); });

        buttonEventTrigger.triggers.Add(selectTrigger);


        // Add hover event
        EventTrigger.Entry pointerHoverTrigger = new EventTrigger.Entry();


        selectTrigger.eventID = EventTriggerType.PointerEnter;
        selectTrigger.callback.AddListener((BaseEventData eventData) => { SelectRepresentedLevel(); });

        buttonEventTrigger.triggers.Add(selectTrigger);

        SelectionButton.onClick.AddListener(SelectRepresentedLevel);
    }

    // Update is called once per frame
    void Update()
    {

    }

    public void InitializeWithStageInfo(StageDataManager.StageInfo newStageInfo)
    {
        mStageStats = newStageInfo;
        mRepresentedStageName = newStageInfo.Name;

        // Set the sprite from the stage info
        ThumbnailImage.sprite = mStageStats.StartingStatsObject.BackgroundImage;
    }

    public string GetRepresentedStageName()
    {
        return mStageStats.Name;
    }

    public void OnSelect(BaseEventData eventData)
    {
        SelectRepresentedLevel();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        EventSystem.current.SetSelectedGameObject(SelectionButton.gameObject);

        //SelectRepresentedLevel();
    }


    public void SelectRepresentedLevel()
    {
        OnSelectedEvent.Invoke(mStageStats);

    }

    public void TriggerSelect()
    {
        EventSystem.current.SetSelectedGameObject(SelectionButton.gameObject);
    }
}
