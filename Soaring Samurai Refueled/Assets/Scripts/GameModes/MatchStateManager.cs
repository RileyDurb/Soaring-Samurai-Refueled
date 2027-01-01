using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using Unity.VisualScripting;
using UnityEngine;
using AudioEvents;
using System.Data;
using UnityEngine.InputSystem;

public class MatchStateManager : MonoBehaviour
{
    // Private class and enum definitions ////////////////////////////////////////////////////////
    public enum MatchState
    {
        PreRound,
        InProgress,
        PostRound,
        GameEnd
    }

    public class AttackHitPackage
    {
        public int AttackingPlayerIndex = -1;
        public int RecievingPlayerIndex = -1;
        public Hitbox.AttackCurrentData AttackCurrentData;
        public Hitbox.AttackDefinition AttackInfo;
    }


    // Events //////////////////////////////////////////////////////////////////////////////////////
    public Action<int> PlayerDefeated;
    public Action<int, int> PlayerRoundWin; // Event for saying a player has won, sends the player index as the 1st parameter, and the new number of round wins in this match as the second parameter
    public Action OnInitMatch;
    public Action<int> OnPlayerJoined;


    // Private variables ///////////////////////////////////////////////////////////////////////////
    private List<PlayerCombatController> mPlayers = new List<PlayerCombatController>();
    [SerializeField] MatchTuningStats mMatchStats;
    ActionList mActionList = new ActionList();
    MatchState mCurrMatchState = MatchState.PreRound;

    // Scene object references
    StageDataManager mStageDataManagerRef;

    // Round Start Message Variables
    [SerializeField] GameObject mMatchStartMessagePrefab;
    GameObject mMatchStartMessageObject;

    // Match win menu variables
    [SerializeField] GameObject mMatchWinMenuPrefab;
    GameObject mMatchWinMenuObject;


    // Sudden death variables
    [SerializeField] GameObject mSuddenDeathMessagePrefab;
    GameObject mSuddenDeathMessageObject;
    bool mInSuddenDeath = false;

    // Round Win message variables
    [SerializeField] GameObject mRoundWinMessagePrefab;
    GameObject mRoundWinMessageObject;

    // Round Tie message variables
    [SerializeField] GameObject mRoundTieMessagePrefab;
    GameObject mRoundTieMessageObject;
    public GameObject mTempSharedClashParticlesPrefab;
    GameObject mTempSharedClashParticlesObjectRef;

    public SoundEvent mClashSFXEvent;

    // Round timer variables
    [SerializeField] GameObject mRoundTimerPrefab;
    float mCurrMatchTimer = -1.0f;
    Dictionary<int, int> mCurrRoundWins = new Dictionary<int, int>(); // Number of round wins for the current match, keyed by which player won them
    Dictionary<int, int> mTotalRoundWins = new Dictionary<int, int>(); // Number of total round wins for all consecutive matches played in this matchup, keyed by which player won them

    // Fade transition variables
    [SerializeField] GameObject mFadeObjectPrefab;
    int mCurrRoundNumber = 0;

    bool mTimerPaused = false;

    public List<Tuple<int, Hitbox.AttackCurrentData>> mHitsThisFrame = new List<Tuple<int, Hitbox.AttackCurrentData>>();
    public List<AttackHitPackage> mAttackHitsThisFrame = new List<AttackHitPackage>();

    // Round Start saving
    Dictionary<int, Vector2> mCurrRoundStartPositions = new Dictionary<int, Vector2>();


    // Getters and setters
    public List<PlayerCombatController> PlayerList { get { return mPlayers; } }

    public int CurrRoundTimeTrimmed { get { return (int)mCurrMatchTimer; } }

    public MatchState CurrMatchState { get { return mCurrMatchState; } }

    public float RoundTimeUntrimmed { set { mCurrMatchTimer = value; } }

    public MatchTuningStats MatchStats { get { return mMatchStats; } }
    public bool TimerPaused {
        get { return mTimerPaused; }
        set { mTimerPaused = value; }
    }

    // Start is called before the first frame update
    void Start()
    {
        mPlayers.Clear(); // Don't need to clear list if scence is always reloading, so can remove this if we only reload, but otherwise, want to clear the list and readd all players

        mStageDataManagerRef = PersistentScopeManagers.Instance.GetComponent<StageDataManager>(); // get and save stage data manager object

        MatchSetupSelectionInfo setupSelections = PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>();
        string selectedStageName = setupSelections.GetSelectedStageName();
        if (selectedStageName == null)
        {
            selectedStageName = setupSelections.GetDefaultStageName();
        }
        mStageDataManagerRef.SetStage(selectedStageName); // Sets stage from the currently selected stage

        // Makes a list of all current players
        PlayerCombatController[] players = FindObjectsByType<PlayerCombatController>(FindObjectsSortMode.None);
        int i = 0;
        foreach (PlayerCombatController player in players)
        {
            player.SetPlayerIndex(i, false); // Set player index, defaulting to making the player non player controlled until posessed by an input manager

            mPlayers.Add(player);
            i++;
        }


        // Subscribe player defeated function to player defeated event
        PlayerDefeated += HandlePlayerDefeated;

        // Subscribe bgm playing to on init match
        OnInitMatch += PlayMatchStartSoundtrack;

        // Subscribe character color setup and any other selections made to be applied on init matcn
        OnInitMatch += ApplyAllCharacterSetups;



        // Subscribe to input mapping changing
        InputBindingsManager inputBindingsMan = PersistentScopeManagers.Instance.GetComponent<InputBindingsManager>();
        inputBindingsMan.OnInputMappingSwitch += UpdatePlayerInputBindingMap;

        // Create round timer
        LevelScopeManagers.Instance.GetComponent<HUDManager>().AddInfoItem(mRoundTimerPrefab);

        OnPlayerJoined += UpdateCPUActivityOnPlayerJoin;


        StartFade();

        StartCoroutine(RestartMatchNextFrame());
    }

    // Update is called once per frame
    void Update()
    {
        float cappedUnscaledDT = Mathf.Clamp(Time.unscaledDeltaTime, 0.0f, 0.33f); // Cap dt because unscaled dt is not caapped
        mActionList.Update(cappedUnscaledDT);

        // Update match time
        if (mCurrMatchState == MatchState.InProgress && mInSuddenDeath == false && mTimerPaused == false)
        {
            mCurrMatchTimer -= Time.deltaTime;

            if (mCurrMatchTimer <= 0.0f) // If time is up
            {
                // Handle timeout win
                HandleTimerUp();   
            }
        }

        // Handle all queued hits
        if (mAttackHitsThisFrame.Count > 0)
        {
            for (int i = mAttackHitsThisFrame.Count - 1; i >= 0; i--)
            {
                // Apply the current attack
                AttackHitPackage currAttack = mAttackHitsThisFrame[i];
                if (currAttack.AttackCurrentData.IsClashing) // Handle clashing by also playing certain other FX, mainly the clash sound effect
                {
                    // If we can find the other clashing attack, where the attacking player of that attack is the one recieving the current attack
                    AttackHitPackage otherClashingAttack = mAttackHitsThisFrame.Find((AttackHitPackage otherAttack) => { return otherAttack.AttackingPlayerIndex == currAttack.RecievingPlayerIndex; });

                    if (otherClashingAttack != null)
                    {
                        PlayerCombatController recievingClashingPlayer = GetPlayerByIndex(currAttack.RecievingPlayerIndex);

                        if (mTempSharedClashParticlesPrefab != null)
                        {
                            // Spawn mutual clash background shockwave in between the two players
                            mTempSharedClashParticlesObjectRef = Instantiate(mTempSharedClashParticlesPrefab, recievingClashingPlayer.transform.position + (recievingClashingPlayer.OpponentRef.transform.position - recievingClashingPlayer.transform.position) * .5f, Quaternion.identity);
                        }

                        PersistentScopeManagers.Instance.GetComponent<AudioManager>().PlayEvent(mClashSFXEvent);


                        // Make each player take the attack
                        if (recievingClashingPlayer is IDamageable)
                        {
                            (recievingClashingPlayer as IDamageable).TakeDamage(currAttack.AttackCurrentData, currAttack.AttackInfo);
                        }


                        if (recievingClashingPlayer.OpponentRef is IDamageable)
                        {
                            (recievingClashingPlayer.OpponentRef as IDamageable).TakeDamage(otherClashingAttack.AttackCurrentData, otherClashingAttack.AttackInfo);
                        }


                        // Remove both clashing hits, now that they've been handled
                        mAttackHitsThisFrame.RemoveAt(i);
                        mAttackHitsThisFrame.Remove(otherClashingAttack);

                        i--; // Decrement i because we removed 2 objects

                    }
                    else // For some reason could not find other clashing attack. Just make opponent take damage from this attack, should investigate though to see if this is an issue
                    {
                        PlayerCombatController recievingClashingPlayer = GetPlayerByIndex(currAttack.RecievingPlayerIndex);

                        if (recievingClashingPlayer is IDamageable)
                        {
                            (recievingClashingPlayer as IDamageable).TakeDamage(currAttack.AttackCurrentData, currAttack.AttackInfo);
                        }

                    }

                }
                else // Handle the hit normally by just sending the attack to the damaged player, and letting the attacker know it hit
                {
                    PlayerCombatController hitPlayer = GetPlayerByIndex(currAttack.RecievingPlayerIndex);

                    if (hitPlayer is IDamageable)
                    {
                        (hitPlayer as IDamageable).TakeDamage(currAttack.AttackCurrentData, currAttack.AttackInfo);
                    }

                    PlayerCombatController attackingPlayer = GetPlayerByIndex(currAttack.AttackingPlayerIndex);

                    if (attackingPlayer is IDamageable)
                    {
                        attackingPlayer.HitOpponentWithAttack(currAttack.AttackCurrentData, currAttack.AttackInfo);
                    }
                }
            }

            // After all potential clashes have been handled, clear list of hits
            mAttackHitsThisFrame.Clear();
        }
    }

    public void OnDestroy()
    {
        // Unsubscribe from input binding switching
        if (PersistentScopeManagers.Instance != null)
        {
            InputBindingsManager inputBindingsMan = PersistentScopeManagers.Instance.GetComponent<InputBindingsManager>();
            inputBindingsMan.OnInputMappingSwitch -= UpdatePlayerInputBindingMap;
        }


    }

    // Private Helper functions /////////////////////////////////////////////////////////////////////
    void RestartRound()
    {
        int numPlayers = mPlayers.Count;
        Vector2 currSpawnVec = Vector2.left * mMatchStats.PlayerStartOffsetDistance;

        float playerOffsetAngle = 360.0f / numPlayers;

        // Get the player list sorted by the start order that was selected, and put players in fixed positions based on the order (position 0 is leftmost, ect.)
        List<PlayerCombatController> startPositionSortedPlayers = new List<PlayerCombatController>();
        GetRoundPositionSortedPlayerList(ref startPositionSortedPlayers);

        for (int i = 0; i < numPlayers; i++)
        {
            PlayerCombatController currPlayer = startPositionSortedPlayers[i];

            if (mCurrRoundNumber == 0) // If on the first round
            {
                if (mMatchStats.ResetPositionsOnMatchStart)
                {
                    // Reset player position
                    currPlayer.GetComponent<Rigidbody2D>().position = currSpawnVec + mStageDataManagerRef.mCurrStageInfo.StartingStatsObject.MatchStartCenterPosition;
                }
            }
            else // For subsequent rounds
            {
                if (mMatchStats.ResetPositionsOnRoundStart)
                {
                    // Reset player position
                    currPlayer.GetComponent<Rigidbody2D>().position = currSpawnVec + mStageDataManagerRef.mCurrStageSectionStats.MatchStartCenterPosition;
                }
            }


            if (mMatchStats.ClearForcesOnRestart)
            {
                PhysicsApplier physicsApplier = currPlayer.GetComponent<PhysicsApplier>();
                physicsApplier.mDirectionalForces.ClearAllForces();
                physicsApplier.mUncappedDirectionalForces.ClearAllForces();
                physicsApplier.mRotationalForces.ClearAllForces();
            }

            currPlayer.GetComponent<PoolContainer>().GetPool("Health").ResetPool();
            currPlayer.GetComponent<PoolContainer>().GetPool("Gas").ResetPool();

            currPlayer.GetComponent<StateManagerPlayer>().EnterState(PlayerStates.Ready);

            // Save start position for purposes such as the cinematics knowing where to end the player at
            mCurrRoundStartPositions[currPlayer.PlayerIndex] = currPlayer.GetComponent<Rigidbody2D>().position;

            // Do other restarting stuff as needed

            // Rotate spawn vec
            currSpawnVec = Quaternion.Euler(0, 0, playerOffsetAngle) * currSpawnVec;
        }

        InitRoundState(); // Inits state info like the timer

        if (mMatchStats.PlayPreMatchSequence && mCurrRoundNumber == 0)
        {
            //StartCoroutine(StartCinematicsAfterFixedUpdate());
            StartPreRoundCinematics();
        }
        else
        {
            StartPreRound();
        }
    }

    public IEnumerator StartCinematicsAfterFixedUpdate()
    {
        yield return new WaitForFixedUpdate();

        StartPreRoundCinematics();
    }

    void StartPreRoundCinematics()
    {
        // Block all movement and combat input
        LevelScopeManagers.Instance.GetComponent<InputBlockingManager>().BlockInputType(InputBlockingManager.InputType.CombatAction);
        LevelScopeManagers.Instance.GetComponent<InputBlockingManager>().BlockInputType(InputBlockingManager.InputType.MovementAction);

        Camera camComponent = Camera.main;
        CameraFollow camBehaviour = camComponent.GetComponent<CameraFollow>();
        
        // Setup camera
        camBehaviour.CurrFollowMode = CameraFollow.FollowMode.NoFollow;
        camBehaviour.transform.position = new Vector3(mStageDataManagerRef.mCurrStageSectionStats.MatchStartCenterPosition.x, mStageDataManagerRef.mCurrStageSectionStats.MatchStartCenterPosition.y, camBehaviour.transform.position.z);
        camComponent.orthographicSize = mMatchStats.CinematicCamSize / 2.0f;

        float currTimePassed = 0.0f;
        float maxFlyInTimeVariation = 0.0f;
        for (int i = 0; i < mPlayers.Count; i++)
        {
            PlayerCombatController currPlayer = GetPlayerByIndex(i);
            Vector3 targetPlayerPos = mCurrRoundStartPositions[i];
            //currPlayer.GetComponent<Rigidbody2D>().Sleep();

            // Set into a starting position off screen
            Vector3 startingPosition = targetPlayerPos + mMatchStats.CinematicStartingOffset.ConvertTo<Vector3>();
            currPlayer.GetComponent<Rigidbody2D>().position = startingPosition;
            currPlayer.transform.position = startingPosition;
            float flyInTimeVariation = MyRandom.RandomRange(mMatchStats.CinematicFlyInTimeVariationMinMax.x, mMatchStats.CinematicFlyInTimeVariationMinMax.y);
            if (flyInTimeVariation > maxFlyInTimeVariation)
            {
                maxFlyInTimeVariation = flyInTimeVariation;
            }
            mActionList.AddActionMove(currPlayer.gameObject, targetPlayerPos, mMatchStats.CinematicFlyInTime + flyInTimeVariation, 0.0f, mMatchStats.CinematicFlyInEasing, mMatchStats.CinematicFlyInEasingCurve);


        }

        currTimePassed += mMatchStats.CinematicFlyInTime;

        // If our time variation is later than wait time after flying in, add difference to the time we wait so we don't end later and affect any of the preround behaviour
        if (maxFlyInTimeVariation > mMatchStats.CinematicWaitTimeAfterFlyIn)
        {
            currTimePassed += maxFlyInTimeVariation - mMatchStats.CinematicWaitTimeAfterFlyIn;
        }
        // Wait for a defined time after flying in, then start pre-round
        mActionList.AddActionCallback(() => { EndPreRoundCinematicsAndStartPreRound(); }, currTimePassed + mMatchStats.CinematicWaitTimeAfterFlyIn);

    }

    void EndPreRoundCinematicsAndStartPreRound()
    {
        // Unblock all movement and combat input
        LevelScopeManagers.Instance.GetComponent<InputBlockingManager>().UnblockInputType(InputBlockingManager.InputType.CombatAction);
        LevelScopeManagers.Instance.GetComponent<InputBlockingManager>().UnblockInputType(InputBlockingManager.InputType.MovementAction);

        Camera.main.GetComponent<CameraFollow>().CurrFollowMode = CameraFollow.FollowMode.AllPlayers;

        //for (int i = 0; i < mPlayers.Count; i++)
        //{
        //    PlayerCombatController currPlayer = GetPlayerByIndex(i);
        //    currPlayer.GetComponent<Rigidbody2D>().WakeUp();
        //}

        StartPreRound();
    }

    void StartPreRound()
    {
        mCurrMatchState = MatchState.PreRound;
        
        // Block all combat actions
        LevelScopeManagers.Instance.GetComponent<InputBlockingManager>().BlockInputType(InputBlockingManager.InputType.CombatAction);

        // Spawns match start messages if they don't exist already
        if (mMatchStartMessageObject == null)
        {
            mMatchStartMessageObject = LevelScopeManagers.Instance.GetComponent<MenuManager>().PushPopup(mMatchStartMessagePrefab);
        }

        // Plays animation on match start messages (differes for first round and subsequent rounds, to let subsequent rounds start faster
        if (mCurrRoundNumber == 0)
        {
            mMatchStartMessageObject.GetComponent<AnimationController>().SetAnimationState("MatchStartSequence");
        }
        else
        {
            mMatchStartMessageObject.GetComponent<AnimationController>().SetAnimationState("MatchRound2StartSequence");
        }

        // Set up any delay to players being able to move
        if (mMatchStats.PreRoundMoveAllowDelay > 0.0f)
        {
            // Block movememt right now
            LevelScopeManagers.Instance.GetComponent<InputBlockingManager>().BlockInputType(InputBlockingManager.InputType.MovementAction);
            // Restore movement input allowing after a delay
            mActionList.AddActionCallback(() => { LevelScopeManagers.Instance.GetComponent<InputBlockingManager>().UnblockInputType(InputBlockingManager.InputType.MovementAction); }, mMatchStats.PreRoundMoveAllowDelay);
        }

        // Begin the round after a delay
        float currPreRoundLength = mCurrRoundNumber == 0 ? mMatchStats.FirstPreRoundLength : mMatchStats.SubsequentPreRoundsLength;
        mActionList.AddActionCallback(() => { BeginRound(); }, currPreRoundLength);
    }



    void InitMatch()
    {
        // Reset current round wins
        int[] playersWithRoundWins = mCurrRoundWins.Keys.ToArray();
        foreach (int playerID in playersWithRoundWins)
        {
            mCurrRoundWins[playerID] = 0;
        }

        mCurrRoundNumber = 0;

        mInSuddenDeath = false;

        if (OnInitMatch != null)
        {
            OnInitMatch.Invoke();
        }
    }
    void InitRoundState()
    {
        mCurrMatchTimer = mMatchStats.MaxRoundTime;
    }

    void BeginRound()
    {
        // Unblock combat actions
        LevelScopeManagers.Instance.GetComponent<InputBlockingManager>().UnblockInputType(InputBlockingManager.InputType.CombatAction);

        mCurrMatchState = MatchState.InProgress;
    }
    void TriggerRoundAdvanceSequence(bool wasTie)
    {
        if (wasTie)
        {
            mRoundTieMessageObject = LevelScopeManagers.Instance.GetComponent<HUDManager>().AddInfoItem(mRoundTieMessagePrefab); // Add round tie message
        }
        else
        {
            mRoundWinMessageObject = LevelScopeManagers.Instance.GetComponent<HUDManager>().AddInfoItem(mRoundWinMessagePrefab); // Add round win message
        }

        PersistentScopeManagers.Instance.GetComponent<AudioManager>().PlayEvent(MatchStats.RoundFinishSFX); // Play SFX for round end

        mActionList.AddActionCallback(() => { RestartRound(); }, mMatchStats.MatchEndRestartDelay);
    }

    void TriggerMatchEndSequence(int winningPlayerID)
    {
        print("Match be won");

        // Show the match ending screen after a settable delay
        mActionList.AddActionCallback(() =>
        {
            mMatchWinMenuObject = LevelScopeManagers.Instance.GetComponent<MenuManager>().PushGameplayMenu(mMatchWinMenuPrefab);
            mMatchWinMenuObject.GetComponent<MatchEndMenuFeatures>().SetWinnerNameMessage("Player " + (winningPlayerID + 1).ToString() + " Has Won This Fight");
        },
        mMatchStats.MatchEndMenuPopupDelay);

        PersistentScopeManagers.Instance.GetComponent<AudioManager>().PlayEvent(MatchStats.RoundFinishSFX); // Play SFX for round end (Right now plays the same SFX for the round ending as the match ending)
        mActionList.AddActionTimeScale(gameObject, MatchStats.MatchEndTimeScaleValue, true, "MatchWin", MatchStats.MatchEndTimeScaleDuration, 0.0f,
            MatchStats.MatchEndTimeScaleEasing, // Easing type, if any
            MatchStats.MatchEndTimeScaleCurve); // Custom easing curve, for if the custom easing mode is set

        mActionList.AddActionCallback(gameObject, () => LevelScopeManagers.Instance.GetComponent<TimescaleManager>().RemoveTimeScale("MatchWin"), mMatchStats.MatchEndTimeScaleDuration);

        //mActionList.AddActionCallback(LevelScopeManagers.Instance.GetComponent<TimescaleManager>().RemoveTimeScale())

    }



    void HandleTimerUp()
    {
        // Find highest health remaining, or all highest healths if it's a tie
        List<Tuple<int, float>> mCurrentHighestHealths = new List<Tuple<int, float>>();

        foreach (PlayerCombatController player in mPlayers)
        {
            float currHealth = player.GetComponent<PoolContainer>().GetPool("Health").PoolValue;

            if (mCurrentHighestHealths.Count <= 0) // If no current highest health
            {
                // Save this as current highest
                mCurrentHighestHealths.Add(new Tuple<int, float>(player.PlayerIndex, currHealth));
            }
            else
            {
                if (mCurrentHighestHealths[0].Item2 < currHealth) // If this player has the new highest health
                {
                    mCurrentHighestHealths.Clear(); // Remove all highest healths

                    mCurrentHighestHealths.Add(new Tuple<int, float>(player.PlayerIndex, currHealth)); // Add this as the new highest health
                }
                else if (mCurrentHighestHealths[0].Item2 == currHealth) // If this player's health is the same as current highestr
                {
                    mCurrentHighestHealths.Add(new Tuple<int, float>(player.PlayerIndex, currHealth)); // Add this to the current highest count, for a potential tie or sudden death
                }

                // If it wasn't added to the highest list by here, not the current highest health, move on
            }
        }

        if (mCurrentHighestHealths.Count == 0)
        {
            print("MatchStateManager:Update: Timer ended, but no player with the highest health could be found. Investigate");
        }
        else if (mCurrentHighestHealths.Count == 1) // We have 1 winner
        {
            HandlePlayerWin(mCurrentHighestHealths[0].Item1); // Handle player win, giving the player with the current highest health the win
        }
        else // If there is a tie for the highest healths
        {
            // Make a list of all players that tied for the win
            int[] tieingPlayerIndicies = new int[mCurrentHighestHealths.Count];
            for (int i = 0; i < mCurrentHighestHealths.Count; i++)
            {
                tieingPlayerIndicies[i] = mCurrentHighestHealths[i].Item1;
            }

            // Call handling of the tie for the winning players
            HandleRoundTie(tieingPlayerIndicies);
        }
    }
    void HandlePlayerWin(int winningPlayerID)
    {
        // Inrement number of player wins

        if (mCurrRoundWins.ContainsKey(winningPlayerID))
        {
            mCurrRoundWins[winningPlayerID]++;
            mTotalRoundWins[winningPlayerID]++;
        }
        else
        {
            mCurrRoundWins.Add(winningPlayerID, 1);
            mTotalRoundWins.Add(winningPlayerID, 1);
        }

        if (mInSuddenDeath)
        {
            LevelScopeManagers.Instance.GetComponent<HUDManager>().RemoveInfoItem(mSuddenDeathMessageObject);
            mSuddenDeathMessageObject = null;
        }


        // Call player event for things like round win indicators to respond
        if (PlayerRoundWin != null)
        {
            PlayerRoundWin.Invoke(winningPlayerID, mCurrRoundWins[winningPlayerID]);
        }

        // Increment number of rounds
        mCurrRoundNumber++;

        // handle round advancing
        if (mCurrRoundWins[winningPlayerID] >= mMatchStats.NumRoundsToWin) // If match has been won
        {
            // trigger match end
            mCurrMatchState = MatchState.GameEnd;

            // TODO: Handle ending the round instead of transitioning to post round and restarting
            TriggerMatchEndSequence(winningPlayerID);
        }
        else
        {
            mCurrMatchState = MatchState.PostRound;
            TriggerRoundAdvanceSequence(false);
        }
    }

    void HandleRoundTie(int[] winningPlayerIndices)
    {
        // If all players are 1 win away, go into sudden death
        bool allPlayersOneWinAway = true;
        for (int i = 0; i < winningPlayerIndices.Length; i++)
        {
            // If index is less than 0, it's an unassigned player, likely a debug situation, skip
            if (winningPlayerIndices[i] < 0)
            {
                continue;
            }

            if (mCurrRoundWins.ContainsKey(winningPlayerIndices[i]) == false ||
                mCurrRoundWins[winningPlayerIndices[i]] < mMatchStats.NumRoundsToWin - 1) // If more than one round win away from winning the match
            {
                allPlayersOneWinAway = false;
                break;
            }
        }

        if (allPlayersOneWinAway)
        {
            TriggerSuddenDeath(winningPlayerIndices);
            return;
        }


        // Give each player a win unless they are only 1 win away from a match win
        // This means a win can't happen off of a tie, but each player will get closer to the match win, or a sudden death
        for (int i = 0; i < winningPlayerIndices.Length; i++)
        {
            // If index is less than 0, it's an unassigned player, likely a debug situation, skip
            if (winningPlayerIndices[i] < 0)
            {
                continue;
            }
            if (mCurrRoundWins.ContainsKey(winningPlayerIndices[i]) == false ||
            mCurrRoundWins[winningPlayerIndices[i]] < mMatchStats.NumRoundsToWin - 1) // If more than one round win away from winning the match
            {
                if (mCurrRoundWins.ContainsKey(winningPlayerIndices[i]))
                {
                    mCurrRoundWins[winningPlayerIndices[i]]++;
                    mTotalRoundWins[winningPlayerIndices[i]]++;
                }
                else
                {
                    mCurrRoundWins.Add(winningPlayerIndices[i], 1);
                    mTotalRoundWins.Add(winningPlayerIndices[i], 1);
                }
            }
        }


        // Call player event for things like round win indicators to respond
        if (PlayerRoundWin != null)
        {
            for (int i = 0; i < winningPlayerIndices.Length; i++)
            {
                // If index is less than 0, it's an unassigned player, likely a debug situation, skip
                if (winningPlayerIndices[i] < 0)
                {
                    continue;
                }
                PlayerRoundWin.Invoke(winningPlayerIndices[i], mCurrRoundWins[winningPlayerIndices[i]]);
            }
        }

        // Increment number of rounds
        mCurrRoundNumber++;

        // Move to next round
        mCurrMatchState = MatchState.PostRound;
        TriggerRoundAdvanceSequence(true);
    }

    void TriggerSuddenDeath(int[] suddenDeathPlayers)
    {
        for (int i = 0; i < mPlayers.Count; i++)
        {
            PoolContainer.Pool currHealthPool = mPlayers[i].GetComponent<PoolContainer>().GetPool("Health");
            if (currHealthPool.PoolValue > 0.0f)
            {
                currHealthPool.PoolValue = mMatchStats.SuddenDeathHealthValue;
            }
        }

        mSuddenDeathMessageObject = LevelScopeManagers.Instance.GetComponent<HUDManager>().AddInfoItem(mSuddenDeathMessagePrefab);

        mInSuddenDeath = true;
    }

    void GetRoundPositionSortedPlayerList(ref List<PlayerCombatController> roundStartOrderPlayers)
    {
        // resize list to be able to insert at any point
        for (int i = 0; i < mPlayers.Count; i++)
        {
            roundStartOrderPlayers.Add(null);
        }
        
        HashSet<int> includedPlayerIndicies = new HashSet<int>();

        List<int> playerStartOrder = PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>().GetPlayerSpawnOrder();

        // If no order has been selected (like if the match scene is directly started in the editor) just use default order
        if (playerStartOrder.Count == 0)
        {
            roundStartOrderPlayers = mPlayers;
            return;
        }

        // Make a list of the players sorted by the start position order that was selected
        for (int i = 0; i < playerStartOrder.Count; i++)
        {
            // Skip negative indicies, which are cpus that get added after all assigned players
            if (playerStartOrder[i] < 0)
            {
                continue;
            }

            roundStartOrderPlayers[i] = mPlayers[playerStartOrder[i]];

            includedPlayerIndicies.Add(playerStartOrder[i]);
        }

        // Add any other players  (likely just CPUs) that weren't in the start order to the end
        for (int i = 0; i < mPlayers.Count; i++)
        {
            // Skip any already added players
            if (includedPlayerIndicies.Contains(i))
            {
                continue;
            }

            // Find the first empty spot in the order
            for (int j = 0; j < roundStartOrderPlayers.Count; j++)
            {
                if (roundStartOrderPlayers[j] == null)
                {
                    roundStartOrderPlayers[j] = mPlayers[i]; // Add this player
                    break;
                }

                if (j + 1 == roundStartOrderPlayers.Count)
                {
                    print($"MatchStateManager:GetRoundStartOrderPlayers: player at index {i} could not be placed in round start order");
                }
            }
        }
    }


    void ApplyPlayerCharacterSetup(int playerIndex)
    {
        MatchSetupSelectionInfo setupInfo = PersistentScopeManagers.Instance.GetComponent<MatchSetupSelectionInfo>();
        if (setupInfo.HasSelectedCharacterForPlayer(playerIndex))
        {
            CharacterDataManager.Characters characterToUse = setupInfo.GetSelectedCharacterForPlayer(playerIndex);
            mPlayers[playerIndex].SetCharacterVisuals(characterToUse);
        }

        PlayerCombatController playerController = GetPlayerByIndex(playerIndex);
        if (setupInfo.HasSelectedProfileForPlayer(playerIndex))
        {
            // Add case for setting profile controls
            playerController.SetHealthBarName(setupInfo.GetSelectedProfileForCharacter(playerIndex));

            //if (setupInfo.IsPlayerProfileDefault(playerIndex) == false)
            //{
            //    // Set up controls
            //}
        }
        else // Just default to setting the name as a cpu for now
        {
            playerController.SetHealthBarName($"CPU {playerIndex + 1}");
        }
    }

    public void StartFade()
    {
        LevelScopeManagers.Instance.GetComponent<MenuManager>().PushPopup(mFadeObjectPrefab);
    }
    // Event subscriptions //////////////////////////////////////////////////////////////////////////////////////////////////////////////
    public void HandlePlayerDefeated(int playerID)
    {
        // TODO: make this handle more than 2 players if we want that

        PlayerCombatController winningPlayer = null; 
        // Find winning player
        foreach (PlayerCombatController player in mPlayers)
        {
            if (player.GetComponent<PoolContainer>().GetPool("Health").PoolValue > 0.0f) // If player is still alove
            {
                winningPlayer = player;
                break;
            }
        }

        if (winningPlayer == null)
        {
            print("MatchStateManager: HandlePlayerDefeated: No live player could be found to count as winner");
            return;
        }

        HandlePlayerWin(winningPlayer.PlayerIndex);
    }

    void PlayMatchStartSoundtrack()
    {
        AudioManager audioMan = PersistentScopeManagers.Instance.GetComponent<AudioManager>();
        audioMan.StopEvent(MatchStats.MainMatchBGM); // Stop the bgm so it can restart
        audioMan.PlayEvent(MatchStats.MainMatchBGM);

    }
    
    void ApplyAllCharacterSetups()
    {
        for (int i = 0; i < mPlayers.Count; i++)
        {
            ApplyPlayerCharacterSetup(i);
        }
    }

    void UpdateCPUActivityOnPlayerJoin(int newPlayerIndex)
    {
        if (mMatchStats.StartWithCPUActive)
        {
            foreach (PlayerCombatController player in mPlayers)
            {
                if (player.GetIsNonPlayerControlled())
                {
                    player.GetComponent<AIBehaviour>().SetAIMode(AIBehaviour.AIMode.BehaviourTree);
                }
            }
        }
    }

    void UpdatePlayerInputBindingMap(int playerIndex, string mappingName)
    {

        PlayerInput[] playerInputComponents = FindObjectsByType<PlayerInput>(FindObjectsSortMode.None);

        PlayerInput targetPlayerInput = null;
        for (int i = 0; i < playerInputComponents.Length; i++)
        {
            if (playerInputComponents[i].playerIndex == playerIndex)
            {
                targetPlayerInput = playerInputComponents[i];
                break;
            }
        }

        if (targetPlayerInput == null)
        {
            print($"MatchStateManager:UpdatePlayerInputBindingMap: No player input of selected player index {playerIndex} exists");
            return;
        }

        targetPlayerInput.SwitchCurrentActionMap(mappingName);
    }

    
    // Public interface /////////////////////////////////////////////////////////////////////////////////

    public IEnumerator RestartMatchNextFrame()
    { 
        yield return new WaitForNextFrameUnit();

        RestartMatch(false);
    }
    public void RestartMatch(bool applyFade = true)
    {
        if (applyFade)
        {
            StartFade();
        }

        mActionList.Clear();

        InitMatch();

        RestartRound();
    }

    public PlayerCombatController GetPlayerByIndex(int playerIndex)
    {
        PlayerCombatController targetPlayer = mPlayers.Find((PlayerCombatController player) => { return player.PlayerIndex == playerIndex; });
        return targetPlayer;
    }

    public void ResetPlayerPositions()
    {
        int numPlayers = mPlayers.Count;
        Vector2 currSpawnVec = Vector2.left * mMatchStats.PlayerStartOffsetDistance;

        float playerOffsetAngle = 360.0f / numPlayers;

        for (int i = 0; i < numPlayers; i++)
        {
            PlayerCombatController currPlayer = mPlayers[i];

            // Reset player position
            currPlayer.GetComponent<Rigidbody2D>().position = currSpawnVec;


            if (mMatchStats.ClearForcesOnRestart)
            {
                PhysicsApplier physicsApplier = currPlayer.GetComponent<PhysicsApplier>();
                physicsApplier.mDirectionalForces.ClearAllForces();
                physicsApplier.mUncappedDirectionalForces.ClearAllForces();
                physicsApplier.mRotationalForces.ClearAllForces();
            }

            currPlayer.GetComponent<StateManagerPlayer>().EnterState(PlayerStates.Ready);

            // Rotate spawn vec
            currSpawnVec = Quaternion.Euler(0, 0, playerOffsetAngle) * currSpawnVec;
        }
    }
}
