using System;
using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Central coordinator for the PAWLSE Animal Encounter & Rescue sequence.
/// Manages encounter lifecycle, stage transitions, camera framing, player movement lock,
/// decision evaluation, trust updates, and rescue completion.
/// </summary>
public class AnimalEncounterManager : MonoBehaviour
{
    public static AnimalEncounterManager Instance { get; private set; }

    [Header("Core Components")]
    [SerializeField] private EncounterUIManager uiManager;
    [SerializeField] private RescueDecisionManager decisionManager;
    [SerializeField] private TrustManager trustManager;
    [SerializeField] private RescueCompletionManager completionManager;
    [SerializeField] private TreatCounter treatCounter;
    [SerializeField] private RescueCutsceneController cutsceneController;

    [Header("Optional Camera Framing")]
    [SerializeField] private CinemachineCamera cinemachineCamera;
    [SerializeField] private float encounterCameraOrthoOffset = 0.65f;
    [SerializeField] private float encounterCameraYOffset = -1.45f;

    private enum EncounterPhase
    {
        Idle,
        AwaitingChoice,
        ShowingFeedback,
        ShowingCompletion,
        PlayingRescueCutscene
    }

    private EncounterPhase currentPhase = EncounterPhase.Idle;
    private AnimalEncounterTrigger activeTrigger;
    private AnimalData activeAnimalData;
    private AnimalBehaviorController activeBehavior;
    private PlayerMovement activePlayer;
    private int currentStageIndex;
    private RescueDecisionResult lastDecisionResult;

    // Camera framing backup state
    private Transform previousCameraTarget;
    private float previousCameraOrthoSize;
    private GameObject cameraFocusAnchor;
    private bool cameraModified;

    public bool IsEncounterActive => currentPhase != EncounterPhase.Idle;
    public AnimalData ActiveAnimalData => activeAnimalData;
    public int CurrentStageIndex => currentStageIndex;
    public TrustManager Trust => trustManager;
    public RescueCompletionManager Completion => completionManager;

    public event Action<AnimalData> OnEncounterStarted;
    public event Action<AnimalData, int> OnStagePresented;
    public event Action<AnimalData> OnEncounterCompleted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[AnimalEncounterManager] Duplicate manager detected; keeping first instance.");
            return;
        }

        Instance = this;
        EnsureDependencies();
    }

    private void OnEnable()
    {
        EnsureDependencies();
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void OnDestroy()
    {
        if (cameraFocusAnchor != null)
        {
            if (Application.isPlaying)
                Destroy(cameraFocusAnchor);
            else
                DestroyImmediate(cameraFocusAnchor);
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void Configure(
        EncounterUIManager ui,
        RescueDecisionManager decision,
        TrustManager trust,
        RescueCompletionManager completion,
        TreatCounter treats,
        CinemachineCamera cam)
    {
        UnsubscribeEvents();
        uiManager = ui;
        decisionManager = decision;
        trustManager = trust;
        completionManager = completion;
        treatCounter = treats;
        cinemachineCamera = cam;
        SubscribeEvents();
    }

    public void EnsureDependencies()
    {
        if (decisionManager == null)
            decisionManager = GetComponent<RescueDecisionManager>();

        if (trustManager == null)
            trustManager = GetComponent<TrustManager>();

        if (completionManager == null)
            completionManager = GetComponent<RescueCompletionManager>();

        if (treatCounter == null)
            treatCounter = TreatCounter.Instance != null ? TreatCounter.Instance : FindAnyObjectByType<TreatCounter>();

        if (uiManager == null)
            uiManager = FindAnyObjectByType<EncounterUIManager>(FindObjectsInactive.Include);

        if (cinemachineCamera == null)
            cinemachineCamera = FindAnyObjectByType<CinemachineCamera>();

        if (cutsceneController == null)
            cutsceneController = GetComponent<RescueCutsceneController>() ?? FindAnyObjectByType<RescueCutsceneController>();
    }

    public bool StartEncounter(
        AnimalEncounterTrigger trigger,
        AnimalData animalData,
        AnimalBehaviorController behaviorController,
        PlayerMovement playerMovement)
    {
        if (IsEncounterActive)
        {
            return false;
        }

        if (animalData == null || !animalData.HasValidStages())
        {
            Debug.LogWarning("[AnimalEncounterManager] Cannot start encounter: AnimalData is null or has no stages.");
            return false;
        }

        EnsureDependencies();
        SubscribeEvents();

        activeTrigger = trigger;
        activeAnimalData = animalData;
        activeBehavior = behaviorController;
        activePlayer = playerMovement;
        currentStageIndex = 0;

        // 1. Pause player movement and face the animal
        if (activePlayer != null)
        {
            activePlayer.SetMovementEnabled(false);
            if (activeBehavior != null)
            {
                activePlayer.FacePosition(activeBehavior.transform.position);
            }
        }

        // 2. Initialize animal encounter state
        if (activeBehavior != null)
        {
            activeBehavior.BeginEncounter(activePlayer != null ? activePlayer.transform : null, animalData.vocalizationClip);
        }

        // 3. Frame both player and animal with Cinemachine if available
        FrameEncounterCamera();

        // 4. Initialize trust progression (disabled automatically for injured/highly defensive animals)
        bool usesTrust = animalData.usesTrustProgression &&
                         animalData.encounterProfile != EncounterProfileType.InjuredOrHighlyDefensive;

        if (trustManager != null)
        {
            trustManager.Initialize(animalData.initialTrustState, usesTrust);
        }

        // 5. Open UI and display first stage
        int treats = treatCounter != null ? treatCounter.Treats : 0;
        if (uiManager != null)
        {
            uiManager.ShowEncounter(
                animalData,
                treats,
                trustManager != null ? trustManager.CurrentState : animalData.initialTrustState,
                trustManager != null ? trustManager.GetNormalizedProgress() : 0.25f,
                usesTrust);
        }

        OnEncounterStarted?.Invoke(animalData);
        PresentCurrentStage();
        return true;
    }

    public void SelectChoice(int choiceIndex)
    {
        if (currentPhase != EncounterPhase.AwaitingChoice || activeAnimalData == null)
        {
            return;
        }

        RescueStageData stage = activeAnimalData.stages[currentStageIndex];
        if (decisionManager == null)
        {
            Debug.LogWarning("[AnimalEncounterManager] RescueDecisionManager is missing.");
            return;
        }

        // Lock input immediately so the player cannot select multiple answers simultaneously
        currentPhase = EncounterPhase.ShowingFeedback;

        lastDecisionResult = decisionManager.EvaluateChoice(stage, choiceIndex, treatCounter, trustManager);
        if (!lastDecisionResult.isValid)
        {
            currentPhase = EncounterPhase.AwaitingChoice;
            if (uiManager != null)
                uiManager.SetChoiceButtonsInteractable(true);
            return;
        }

        // If the player gave a treat, stop and silence growling immediately
        if (activeBehavior != null && lastDecisionResult.consumedTreat)
        {
            activeBehavior.SilenceGrowlingAfterTreat();
        }

        // Play animal and optional player reactions
        if (activeBehavior != null && lastDecisionResult.reactionToPlay != AnimalReactionType.None)
        {
            activeBehavior.PlayReaction(lastDecisionResult.reactionToPlay);
        }

        if (activePlayer != null && !string.IsNullOrEmpty(lastDecisionResult.playerAnimationTrigger))
        {
            activePlayer.PlayActionTrigger(lastDecisionResult.playerAnimationTrigger);
        }

        // Display educational feedback
        if (uiManager != null)
        {
            uiManager.ShowFeedback(lastDecisionResult);
        }
    }

    public void ContinueFromFeedback()
    {
        if (currentPhase != EncounterPhase.ShowingFeedback || activeAnimalData == null)
        {
            return;
        }

        if (!lastDecisionResult.isCorrect)
        {
            // Incorrect answer: allow the player to try the same rescue stage again
            PresentCurrentStage(playEntryReaction: false);
            return;
        }

        // Correct answer: advance to the next stage or complete the rescue
        currentStageIndex++;
        if (currentStageIndex < activeAnimalData.stages.Length)
        {
            PresentCurrentStage(playEntryReaction: true);
        }
        else
        {
            EnterCompletionState();
        }
    }

    public void FinishEncounter()
    {
        if (currentPhase != EncounterPhase.ShowingCompletion)
        {
            return;
        }

        AnimalData completedAnimal = activeAnimalData;
        AnimalBehaviorController completedBehavior = activeBehavior;
        PlayerMovement completedPlayer = activePlayer;

        if (uiManager != null)
        {
            uiManager.HideAll();
        }

        if (completedBehavior != null)
        {
            completedBehavior.StopVocalization(0.15f);
        }

        if (activeTrigger != null)
        {
            activeTrigger.MarkCompleted();
        }

        EnsureDependencies();

        // Play the Rescue Transition cutscene (Success Hearts -> Van drives in -> Volunteer assists -> Van leaves)
        if (Application.isPlaying && cutsceneController != null && completedBehavior != null)
        {
            currentPhase = EncounterPhase.PlayingRescueCutscene;
            cutsceneController.PlayRescueCutscene(
                completedBehavior.gameObject,
                completedPlayer,
                () => FinalizeEncounterCleanup(completedAnimal, completedPlayer));
            return;
        }

        FinalizeEncounterCleanup(completedAnimal, completedPlayer);
    }

    private void FinalizeEncounterCleanup(AnimalData completedAnimal, PlayerMovement completedPlayer)
    {
        RestoreCamera();

        if (completionManager != null)
        {
            completionManager.ResumeGameplay(completedPlayer);
        }
        else if (completedPlayer != null)
        {
            completedPlayer.SetMovementEnabled(true);
        }

        activeTrigger = null;
        activeAnimalData = null;
        activeBehavior = null;
        activePlayer = null;
        currentStageIndex = 0;
        currentPhase = EncounterPhase.Idle;

        OnEncounterCompleted?.Invoke(completedAnimal);
    }

    private void PresentCurrentStage(bool playEntryReaction = true)
    {
        if (activeAnimalData == null || currentStageIndex < 0 || currentStageIndex >= activeAnimalData.stages.Length)
        {
            return;
        }

        RescueStageData stage = activeAnimalData.stages[currentStageIndex];
        currentPhase = EncounterPhase.AwaitingChoice;

        if (playEntryReaction && activeBehavior != null && stage.stageEntryReaction != AnimalReactionType.None)
        {
            activeBehavior.PlayReaction(stage.stageEntryReaction);
        }

        int treats = treatCounter != null ? treatCounter.Treats : 0;
        bool usesTrust = trustManager != null && trustManager.IsTrustApplicable;

        if (uiManager != null)
        {
            uiManager.ShowStage(stage, currentStageIndex, activeAnimalData.stages.Length, treats, usesTrust);
        }

        OnStagePresented?.Invoke(activeAnimalData, currentStageIndex);
    }

    private void EnterCompletionState()
    {
        currentPhase = EncounterPhase.ShowingCompletion;

        if (completionManager != null)
        {
            completionManager.RecordRescue(activeAnimalData, activeBehavior);
        }
        else if (activeBehavior != null)
        {
            activeBehavior.PlayReaction(AnimalReactionType.RescueAssisted);
        }

        int totalRescued = completionManager != null ? completionManager.RescuedCount : 1;
        if (uiManager != null)
        {
            uiManager.ShowCompletion(activeAnimalData, totalRescued);
        }
    }

    private void FrameEncounterCamera()
    {
        if (cinemachineCamera == null || activePlayer == null || activeBehavior == null)
        {
            return;
        }

        previousCameraTarget = cinemachineCamera.Target.TrackingTarget;
        previousCameraOrthoSize = cinemachineCamera.Lens.OrthographicSize;

        if (cameraFocusAnchor == null)
        {
            cameraFocusAnchor = new GameObject("EncounterCameraFocusAnchor");
        }

        Vector3 midpoint = (activePlayer.transform.position + activeBehavior.transform.position) * 0.5f;
        float targetOrtho = previousCameraOrthoSize + encounterCameraOrthoOffset;
        Vector3 desiredFocus = new Vector3(midpoint.x, midpoint.y + encounterCameraYOffset, 0f);

        // Clamp encounter camera focus so the viewport never pans past the bottom edge of the extended grass foreground
        ParkBoundsController parkBounds = FindAnyObjectByType<ParkBoundsController>();
        if (parkBounds != null)
        {
            Camera mainCam = Camera.main;
            float aspect = mainCam != null ? mainCam.aspect : (16f / 9f);
            desiredFocus = parkBounds.ClampCameraPosition(desiredFocus, targetOrtho, aspect);
        }

        cameraFocusAnchor.transform.position = desiredFocus;

        var target = cinemachineCamera.Target;
        target.TrackingTarget = cameraFocusAnchor.transform;
        cinemachineCamera.Target = target;

        var lens = cinemachineCamera.Lens;
        lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
        lens.OrthographicSize = targetOrtho;
        lens.Dutch = 0f;
        cinemachineCamera.Lens = lens;

        CinemachineConfiner2D confiner = cinemachineCamera.GetComponent<CinemachineConfiner2D>();
        if (confiner != null)
        {
            confiner.InvalidateLensCache();
        }

        cameraModified = true;
    }

    private void RestoreCamera()
    {
        if (!cameraModified || cinemachineCamera == null)
        {
            return;
        }

        var target = cinemachineCamera.Target;
        target.TrackingTarget = previousCameraTarget != null
            ? previousCameraTarget
            : (activePlayer != null ? activePlayer.transform : null);
        cinemachineCamera.Target = target;

        var lens = cinemachineCamera.Lens;
        lens.ModeOverride = LensSettings.OverrideModes.Orthographic;
        lens.OrthographicSize = previousCameraOrthoSize;
        lens.Dutch = 0f;
        cinemachineCamera.Lens = lens;

        CinemachineConfiner2D confiner = cinemachineCamera.GetComponent<CinemachineConfiner2D>();
        if (confiner != null)
        {
            confiner.InvalidateLensCache();
        }

        cameraModified = false;
    }

    private void HandleTreatsChanged(int newTreatCount)
    {
        if (uiManager != null)
        {
            uiManager.UpdateTreatCount(newTreatCount);
        }
    }

    private void HandleTrustChanged(TrustState state, float progress, bool applicable)
    {
        if (uiManager != null)
        {
            uiManager.UpdateTrustIndicator(state, progress, applicable);
        }
    }

    private void SubscribeEvents()
    {
        UnsubscribeEvents();

        if (uiManager != null)
        {
            uiManager.OnChoiceClicked += SelectChoice;
            uiManager.OnFeedbackContinueClicked += ContinueFromFeedback;
            uiManager.OnCompletionContinueClicked += FinishEncounter;
        }

        if (treatCounter != null)
        {
            treatCounter.OnTreatsChanged += HandleTreatsChanged;
        }

        if (trustManager != null)
        {
            trustManager.OnTrustChanged += HandleTrustChanged;
        }
    }

    private void UnsubscribeEvents()
    {
        if (uiManager != null)
        {
            uiManager.OnChoiceClicked -= SelectChoice;
            uiManager.OnFeedbackContinueClicked -= ContinueFromFeedback;
            uiManager.OnCompletionContinueClicked -= FinishEncounter;
        }

        if (treatCounter != null)
        {
            treatCounter.OnTreatsChanged -= HandleTreatsChanged;
        }

        if (trustManager != null)
        {
            trustManager.OnTrustChanged -= HandleTrustChanged;
        }
    }
}
