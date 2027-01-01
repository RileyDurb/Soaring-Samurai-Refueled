using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public enum FollowMode
    {
        AllPlayers,
        TargetFirstPlayer,
        NoFollow,
        ManualSetTarget
    }

    // Editor accessible values
    [Header("Tunable Values")]
    public float CameraMoveSpeed = 1.0f;
    public float CameraZoomSpeed = 5.0f;
    public float MinZoomMarginSpace = 10.0f; // gives at least this much space on the sides of players
    public float MaxZoomMarginSpace = 50.0f; // Maximum space on the sides of players
    public float ManualTargetMinMarginSpace = 6.0f;
    public float ManualTargetVelocityMarginPercent = 0.2f; // From 0-1 being 0-100%, how much of the target's velocity is added to the min margin size
    [SerializeField] FollowMode mCurrFollowMode = FollowMode.AllPlayers;


    [Header("In Game Set Values")]
    public Vector3 CurrFollowTarget = new Vector3();
    public float CurrTargetVelocityMag = 0.0f;

    // Private variables

    GameObject mDebugFirstPlayer;
    GameObject mManualFollowObject = null;
    List<GameObject> mFollowObjects = new List<GameObject>();

    FollowMode mFollowModeBeforeManual = FollowMode.NoFollow; // temp value for what the mode was before manual follow was set
    float mBaseOrthographicSize = 0.0f;
    float mMinOrthographicSize = 0.0f; // Calculated min camera zoom based on distance between players
    float mMaxOrthographicSize = float.MaxValue; // Calculated max camera zoom based on distance between players

    [SerializeField] bool mUseMarginTrimmingAtMaxDistance = false;
    [SerializeField] float mMarginTrimmingWindowBeforeMaxDistance = 3.0f;
    BehaviourMovementBounds mBoundsManager;
    StageStats mStageStats;

    // Overrides
    bool mIsOverridingCamMoveSpeed = false;
    float mOverrideCamMoveSpeed = 2.0f;
    bool mIsOverridingCamZoomSpeed = false;
    float mOverrideCamZoomSpeed = 3.0f;

    [SerializeField] bool mUseOldCameraMethod = false;

    // Getters and setters

    public GameObject ManualCameraTarget
    {
        set { mManualFollowObject = value; }
    }

    public FollowMode CurrFollowMode
    {
        set { mCurrFollowMode = value; }
    }

    public void SetOverrideCamMoveSpeed(float newOverrideCamSpeed)
    {
        mOverrideCamMoveSpeed = newOverrideCamSpeed;
        mIsOverridingCamMoveSpeed = true;
    }

    public void TurnOverrideCamMoveSpeedOff()
    {
        mIsOverridingCamMoveSpeed = false;
    }

    public void SetOverrideCamZoomSpeed(float newOverrideCamSpeed)
    {
        mOverrideCamZoomSpeed = newOverrideCamSpeed;
        mIsOverridingCamZoomSpeed = true;
    }

    public void TurnOverrideCamZoomSpeedOff()
    {
        mIsOverridingCamZoomSpeed = false;
    }

    // Start is called before the first frame update
    void Start()
    {
        mDebugFirstPlayer = GameObject.Find("Player1");
        mBaseOrthographicSize = GetComponent<Camera>().orthographicSize;

        // Save stage manager
        GameObject stageManager = GameObject.Find("StageManager");
        mBoundsManager = stageManager.GetComponent<BehaviourMovementBounds>();

        // Save stage stats and bind to recieving stage stat updates
        StageDataManager stageDataMan = PersistentScopeManagers.Instance.GetComponent<StageDataManager>();
        mStageStats = stageDataMan.mCurrStageSectionStats;
        stageDataMan.mOnStageSectionChanged += RecieveNewStageSectionStats;

        // Add each player as a follow object
        List<PlayerCombatController> players = LevelScopeManagers.Instance.GetComponent<MatchStateManager>().PlayerList;

        foreach (PlayerCombatController player in players)
        {
            mFollowObjects.Add(player.gameObject);
        }
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if (mDebugFirstPlayer == null)
        {
            mDebugFirstPlayer = GameObject.Find("Player1");
            if (mDebugFirstPlayer == null )
            {
                return;
            }
        }

        // Calculate target position
        // If mode set to no follow, just return, don't do follow behaviour (likely wanting something else to take over
        switch (mCurrFollowMode)
        {
            case FollowMode.NoFollow:
                {
                    return;
                }
            case FollowMode.AllPlayers:
                {
                    CurrFollowTarget = CalculateFollowTargetAllPlayers();
                    break;
                }
            case FollowMode.TargetFirstPlayer:
                {
                    CurrFollowTarget = mDebugFirstPlayer.transform.position; // Target the single player object, intened just for debug functionality
                    break;
                }
            case FollowMode.ManualSetTarget:
                {
                    CurrFollowTarget = mManualFollowObject.transform.position; // Use manually set target
                    break;
                }
        }
        
        // Lerp position closer to target position
        CurrFollowTarget = new Vector3(CurrFollowTarget.x, CurrFollowTarget.y, transform.position.z);
        float currCamMoveSpeed = CameraMoveSpeed;
        if (mIsOverridingCamMoveSpeed)
        {
            currCamMoveSpeed = mOverrideCamMoveSpeed;
        }
        transform.position = transform.position + (CurrFollowTarget - transform.position) * currCamMoveSpeed * Time.deltaTime;

        // Calculate zoom

        // Find target velocity based on follow mode
        switch (mCurrFollowMode)
        {
            case FollowMode.NoFollow:
                {
                    return;
                }
            case FollowMode.AllPlayers:
                {
                    CurrTargetVelocityMag = CalculateFollowVelocityAllPlayers();

                    // Calculate min zoom

                    // find largest distance between players
                    float maxPlayerDistance = 0.0f;
                    Vector2 maxDistanceVec = Vector2.zero;
                    for (int i = 0; i < mFollowObjects.Count; i++)
                    {
                        GameObject currTarget = mFollowObjects[i];
                        for (int j = i + 1;  j < mFollowObjects.Count; j++)
                        {
                            Vector2 vecBetweenPlayers = currTarget.transform.position - mFollowObjects[j].transform.position;

                            // Save new max distances, if any
                            if (Mathf.Abs(vecBetweenPlayers.x) > maxDistanceVec.x)
                            {
                                maxDistanceVec.Set(Mathf.Abs(vecBetweenPlayers.x), maxDistanceVec.y);
                            }

                            if (Mathf.Abs(vecBetweenPlayers.y) > maxDistanceVec.y)
                            {
                                maxDistanceVec.Set(maxDistanceVec.x, Mathf.Abs(vecBetweenPlayers.y));
                            }
                            float distance = vecBetweenPlayers.magnitude;

                            if (distance > maxPlayerDistance)
                            {
                                maxPlayerDistance = distance;
                                //maxDistanceVec = vecBetweenPlayers;
                            }
                        }
                    }

                    // Calculate camera zoom
                    if (mUseOldCameraMethod == false)
                    {
                        // Calculate target zoom for if players are perfectly horizontal, and vertical
                        float verticalFittingZoom = maxPlayerDistance;
                        float horizontalFittingZoom = maxPlayerDistance * Screen.height / Screen.width;

                        float closenessToBeingVertical = Mathf.Abs(Vector2.Dot(Vector2.up, maxDistanceVec.normalized));

                        // Lerp between the horizontal and vertical zooms to match the current player orientation, between those targets
                        //float cameraZoomToFitPlayersX2 = Mathf.Lerp(horizontalFittingZoom, verticalFittingZoom, closenessToBeingVertical);

                        // Apply margin space, and convert to half height, as that's what the orthogonal size we use this value for is
                        float currMinMargin = MinZoomMarginSpace;

                        float maxDistance = Mathf.Lerp(mBoundsManager.MovementBoundsObjectScale.x, mBoundsManager.MovementBoundsObjectScale.y, closenessToBeingVertical);


                        float marginTrimZoneStart = (maxDistance - mMarginTrimmingWindowBeforeMaxDistance);

                        if (mUseMarginTrimmingAtMaxDistance && maxDistanceVec.magnitude > marginTrimZoneStart)
                        {
                            float currAmountOfMarginTrimZone = maxDistance - maxDistanceVec.magnitude;

                            currMinMargin = Mathf.Lerp(currMinMargin, 0.0f, (mMarginTrimmingWindowBeforeMaxDistance - currAmountOfMarginTrimZone) / mMarginTrimmingWindowBeforeMaxDistance);
                        }

                        float cameraZoomToFitPlayersX2 = Mathf.Max(maxDistanceVec.x * Screen.height / Screen.width,maxDistanceVec.y/*)*/);
                        //float cameraZoomAdjustedForScreenWidth = cameraZoomToFitPlayersX2 * Screen.height / Screen.width;

                        //cameraZoomToFitPlayersX2 = Mathf.Lerp(cameraZoomAdjustedForScreenWidth, cameraZoomToFitPlayersX2, closenessToBeingVertical);
                        //cameraZoomToFitPlayersX2 = closenessToBeingVertical > 0.5f ? cameraZoomToFitPlayersX2 : cameraZoomAdjustedForScreenWidth;

                        mMinOrthographicSize = (cameraZoomToFitPlayersX2 + currMinMargin) * 0.5f; // Sets min target zoom to be the max gap between players plus the given margin
                                                                                  //mMaxOrthographicSize = (cameraZoomToFitPlayersX2 + MaxZoomMarginSpace) * 0.5f; // Sets max target zoom to be the max gap between players plus the given margin
                    }
                    else
                    {
                        // Calculate target zoom for if players are perfectly horizontal, and vertical
                        float verticalFittingZoom = maxPlayerDistance;
                        float horizontalFittingZoom = maxPlayerDistance * Screen.height / Screen.width;

                        float closenessToBeingVertical = Mathf.Abs(Vector2.Dot(Vector2.up, maxDistanceVec.normalized));

                        // Lerp between the horizontal and vertical zooms to match the current player orientation, between those targets
                        float cameraZoomToFitPlayersX2 = Mathf.Lerp(horizontalFittingZoom, verticalFittingZoom, closenessToBeingVertical);

                        // Apply margin space, and convert to half height, as that's what the orthogonal size we use this value for is
                        float currMinMargin = MinZoomMarginSpace;
                        float maxDistance = Mathf.Lerp(mBoundsManager.MovementBoundsObjectScale.x, mBoundsManager.MovementBoundsObjectScale.y, closenessToBeingVertical);

                        float marginTrimZoneStart = (maxDistance - mMarginTrimmingWindowBeforeMaxDistance);

                        if (mUseMarginTrimmingAtMaxDistance && maxDistanceVec.magnitude > marginTrimZoneStart)
                        {
                            float currAmountOfMarginTrimZone = maxDistance - maxDistanceVec.magnitude;

                            currMinMargin = Mathf.Lerp(currMinMargin, 0.0f, (mMarginTrimmingWindowBeforeMaxDistance - currAmountOfMarginTrimZone) / mMarginTrimmingWindowBeforeMaxDistance);
                        }
                        mMinOrthographicSize = (cameraZoomToFitPlayersX2 + currMinMargin) * 0.5f; // Sets min target zoom to be the max gap between players plus the given margin
                        mMaxOrthographicSize = (cameraZoomToFitPlayersX2 + MaxZoomMarginSpace) * 0.5f; // Sets max target zoom to be the max gap between players plus the given margin
                    }

                    break;
                }
            case FollowMode.TargetFirstPlayer:
                {
                    CurrTargetVelocityMag = mDebugFirstPlayer.GetComponent<Rigidbody2D>().velocity.magnitude; // Target the single player object, intened just for debug functionality
                    mMinOrthographicSize = 0.0f; // No minimum
                    mMaxOrthographicSize = float.MaxValue; // No set max
                    break;
                }
            case FollowMode.ManualSetTarget:
                {
                    CurrTargetVelocityMag = mManualFollowObject.GetComponent<Rigidbody2D>().velocity.magnitude;  // Use manually set target

                    mMinOrthographicSize = ManualTargetMinMarginSpace + CurrTargetVelocityMag * ManualTargetVelocityMarginPercent; // DifferentMin
                    mMaxOrthographicSize = float.MaxValue; // No set max
                    break;
                }
        }
        // Set the zoom
        SetZoomOnlyCamSpeedBased();
    }

    // Helpers //////////////////////////////////////////////////////////////////////////////

    // Main zoom setting function
    void SetZoomOnlyCamSpeedBased()
    {
        float targetValue = mMinOrthographicSize;
        float currCamZoomSpeed = CameraZoomSpeed;
        if (mIsOverridingCamZoomSpeed)
        {
            currCamZoomSpeed = mOverrideCamZoomSpeed;
        }
        GetComponent<Camera>().orthographicSize = GetComponent<Camera>().orthographicSize + (targetValue - GetComponent<Camera>().orthographicSize) * currCamZoomSpeed * Time.deltaTime;
    }

    // Older zoom setting, scaling up as player speeds were higher
    void SetZoomPlayerSpeedBased(float playerSpeedMagnitude)
    {
        //playerSpeedMagnitude = 0.0f;
        // Figure out whether zooming in or out
        bool isZoomingIn = false;

        float tempTargetValue = Mathf.Clamp(GetComponent<Camera>().orthographicSize, mMinOrthographicSize, mMaxOrthographicSize);

        if (mMinOrthographicSize < GetComponent<Camera>().orthographicSize && playerSpeedMagnitude > 1.0f )
        {
            isZoomingIn = true;
        }


        if (isZoomingIn == true)
        {
            playerSpeedMagnitude = 0.0f; // Zoom in faster instead of zooming out faster
        }

        // Set new zoom based on whether we're zooming in or out, and the zoom bounds
        float targetValue = mBaseOrthographicSize * (1 + playerSpeedMagnitude / mBaseOrthographicSize);
        //if (isZoomingIn)
        //{
           targetValue = Mathf.Clamp(targetValue, mMinOrthographicSize, mMaxOrthographicSize); // Clamp zoom to match distance between players
        //}
        //else
        //{
        //    targetValue = Mathf.Clamp(targetValue, mMinOrthographicSize, mMaxOrthographicSize); // Clamp zoom to match distance between players
        //}

        //if (SimManager.Instance.DebugMode)
        //{
        //    print("SetZoom: orthoSize: " + GetComponent<Camera>().orthographicSize.ToString() + ", targetValue: " + targetValue.ToString() + ", tempTargetValue: " + tempTargetValue.ToString() + ", isZoomingIn: " + isZoomingIn.ToString());
        //}

        GetComponent<Camera>().orthographicSize = GetComponent<Camera>().orthographicSize + (targetValue - GetComponent<Camera>().orthographicSize) * Time.deltaTime;
    }

    // Zoom setting option that sets zoom immediately, without lerping. Probably just find to use this, but the added lerping with a high speed looks nice, and has the same function
    void SetZoomImmediate()
    {
        float targetValue = mMinOrthographicSize;
        GetComponent<Camera>().orthographicSize = targetValue;
    }



    // Calculate the position to lerp towards, when following all players
    Vector3 CalculateFollowTargetAllPlayers()
    {
        // Should always ahave a follow target if calling this, print error if not
        if (mFollowObjects.Count <= 0)
        {
            print("CameraFollow:CalculateFollowTarget: In follow mode but no follow objects exist");
            return new Vector3();
        }
            
        // Get the midpoint of all follow objects
        float averageX = 0;
        float averageY = 0;
        float followZ = transform.position.z;

        foreach (GameObject followPoint in mFollowObjects)
        {
            averageX += followPoint.transform.position.x;
            averageY += followPoint.transform.position.y;
        }

        averageX /= mFollowObjects.Count;
        averageY /= mFollowObjects.Count;

        // Get the total width of the stage movement boundary move restrictions
        Vector2 stageBorderCenterBounds = mStageStats.MaxMoveBounds;

        // get width of inside the stage border
        Vector2 movementBoundsScale = mBoundsManager.MovementBoundsObjectScale;

        // Get width of camera
        Camera mainCam = GetComponent<Camera>();
        Vector2 cameraHalfSize = new Vector2(mainCam.orthographicSize * Screen.width / Screen.height, mainCam.orthographicSize);

        // Finx the max boundary the camera can move so that it can go up against the edge of the player boundaries, but not over (can still exceed move boundaries while the camera is moving over time to smaller boundaries)
        Vector2 cameraMoveMax = movementBoundsScale / 2 + stageBorderCenterBounds / 2 - cameraHalfSize;

        // Clamp follow target within the maximum bounds to stay within the player move boundaries
        Vector3 followTarget = new Vector3(Mathf.Clamp(averageX, -cameraMoveMax.x, cameraMoveMax.x), Mathf.Clamp(averageY, -cameraMoveMax.y, cameraMoveMax.y), followZ);
        return followTarget;
    }

    // For the older velocity based zoom, calculates the total velocity to use to scale the zoom
    float CalculateFollowVelocityAllPlayers()
    {
        if (mFollowObjects.Count <= 0)
        {
            print("CameraFollow:CalculateFollowZoom: In follow mode but no follow objects exist");
            return 0.0f;
        }

        float totalVelocityMag = 0.0f;

        for (int i = 0; i < mFollowObjects.Count; i++)
        {
            totalVelocityMag += mDebugFirstPlayer.GetComponent<Rigidbody2D>().velocity.magnitude;
        }


        return totalVelocityMag;
    }


    void RecieveNewStageSectionStats(StageStats newStageSectionStats)
    {
        mStageStats = newStageSectionStats;
    }
    // //////////////////////////////////////////////////////////////////////////////
    // Public Interface /////////////////////////////////////////////////////////////
    public void InstantMoveToTarget()
    {
        Vector3 targetPos = CurrFollowTarget;
        targetPos = new Vector3(targetPos.x, targetPos.y, transform.position.z);
        transform.position = targetPos;
    }

    // Turns to following the given object, instead of calculating it's own target
    public void ActivateManualFollow(GameObject followTarget)
    {
        mManualFollowObject = followTarget;
        mFollowModeBeforeManual = mCurrFollowMode; // Saves current follow mode for restoring later
        mCurrFollowMode = FollowMode.ManualSetTarget;
    }

    // Deactivates manual follow mode, returning to whatever the previous follow mode was
    public void DeactivateManualFollow()
    {
        mManualFollowObject = null;
        mCurrFollowMode = mFollowModeBeforeManual;
    }

}
