using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FadeScreenTransition : MonoBehaviour
{
    [SerializeField] Image FadeImage;

    [Header("Start Behaviour")]
    [SerializeField] bool PlayFadeOnStart = true;
    [SerializeField] bool RemoveWhenFadeFinished = true;
    [Header("Fade Aesthetics")]
    [SerializeField] float FadeTime = 1.0f;
    [SerializeField] Action_.EasingTypes FadeEasingType = Action_.EasingTypes.None;
    [SerializeField] AnimationCurve CustomFadeEasingCurve = new AnimationCurve();

    ActionList mActionList = new ActionList();


    // Start is called before the first frame update
    void Start()
    {
        if (PlayFadeOnStart)
        {
            StartFade();
        }
    }

    // Update is called once per frame
    void Update()
    {
        mActionList.Update(Time.deltaTime);
    }

    public void StartFade()
    {
        mActionList.Clear(); // Clear any existing actions

        CanvasRenderer fadeObjectRenderer = FadeImage.GetComponent<CanvasRenderer>();
        fadeObjectRenderer.SetAlpha(1.0f); // Start at full visibility

        // Start fade action
        mActionList.AddActionFadeCanvasObject(FadeImage.gameObject, 0.0f, FadeTime, 0.0f, FadeEasingType, false, CustomFadeEasingCurve);

        if (RemoveWhenFadeFinished)
        {
            // Use an action to remove itself when done (NOTE: if another popup is brought up before this finishes, it will remove that one instead, so be careful)
            mActionList.AddActionCallback(() => { LevelScopeManagers.Instance.GetComponent<MenuManager>().PopPopup(); }, FadeTime);
        }
    }
}
