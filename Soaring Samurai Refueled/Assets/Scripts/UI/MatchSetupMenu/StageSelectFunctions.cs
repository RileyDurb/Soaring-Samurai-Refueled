using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class StageSelectFunctions : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI SelectedStageTitle;
    [SerializeField] TextMeshProUGUI SelectedStageSizeText;
    [SerializeField] Image SelectedStageImage;
    [SerializeField] SelectableLevelThumbnail InitiallySelectedStageThumbnail;
    [SerializeField] GameObject CharacterSelectMenuPrefab;


    // Start is called before the first frame update
    void Start()
    {
        InitializeStageOptions();

        InitiallySelectedStageThumbnail.TriggerSelect();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void StartMatch()
    {
        SceneManager.LoadScene(PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().GetMatchSceneName());
    }

    public void OpenPlayerSelect()
    {
        LevelScopeManagers.Instance.GetComponent<MenuManager>().PushPauseMenu(CharacterSelectMenuPrefab);
    }
    public void GoBack()
    {
        SceneManager.LoadScene(PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().GetSceneBeforeStageSelectName());
    }

    public void SelectNewStage(StageDataManager.StageInfo stageStats)
    {
        // Set up selected stage info
        SelectedStageTitle.text = stageStats.Name;
        SelectedStageImage.sprite = stageStats.StartingStatsObject.BackgroundImage;
        string sizeTypeName = stageStats.SizeType.ToString();
        SelectedStageSizeText.text = $"Stage Size: {sizeTypeName}";


        PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().SetNextStageName(stageStats.Name);

    }

    // Private helpers
    private void InitializeStageOptions()
    {
        // NOTE: Currently does not generate any options, and just subscribes to the existing ones. Will probably change to populate this based on the level list, maybe with an optional sorting method

        // Subscribe to each of the level options
        SelectableLevelThumbnail[] levelOptions = GetComponentsInChildren<SelectableLevelThumbnail>();

        foreach (var option in levelOptions)
        {
            option.OnSelectedEvent += SelectNewStage;
        }
    }
}
