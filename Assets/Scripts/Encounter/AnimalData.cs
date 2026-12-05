using System;
using UnityEngine;

public enum AnimalSpecies
{
    Dog,
    Cat,
    Other
}

public enum EncounterProfileType
{
    StandardTrustBuilding,
    InjuredOrHighlyDefensive
}

public enum RescueStageType
{
    Observe,
    ReadTheSigns,
    GainTrust,
    BePatient,
    HelpSafely
}

public enum TrustState
{
    Fearful = 0,
    Cautious = 1,
    CalmingDown = 2,
    MoreComfortable = 3
}

public enum AnimalReactionType
{
    None,
    GrowlOrHiss,
    BackAway,
    ObserveCalmly,
    ApproachCautiously,
    EatTreat,
    Relax,
    RescueAssisted
}

[Serializable]
public class RescueChoiceData
{
    [Header("Choice Display")]
    public string choiceLabel = "A";
    [TextArea(1, 3)]
    public string choiceText;

    [Header("Evaluation")]
    public bool isCorrect;
    public bool consumesTreat;
    [Range(-2, 2)]
    public int trustDelta;

    [Header("Reactions")]
    public AnimalReactionType animalReaction = AnimalReactionType.None;
    public string playerAnimationTrigger;

    [Header("Educational Feedback")]
    public string feedbackTitle;
    [TextArea(2, 5)]
    public string feedbackMessage;
    [Tooltip("Used if consumesTreat is true but the player currently has 0 treats.")]
    [TextArea(2, 4)]
    public string noTreatFeedbackMessage;
}

[Serializable]
public class RescueStageData
{
    public RescueStageType stageType = RescueStageType.Observe;
    public string stageHeader = "RESCUE STEP 1: OBSERVE";
    [Tooltip("Short summary of observable body-language cues shown in the HUD.")]
    public string behaviorCueSummary;
    [Tooltip("Supports {treats} placeholder which is replaced with the live treat count.")]
    [TextArea(2, 5)]
    public string promptText;
    public AnimalReactionType stageEntryReaction = AnimalReactionType.None;
    public bool showTrustIndicator = true;
    public RescueChoiceData[] choices;
}

[CreateAssetMenu(fileName = "NewAnimalEncounterData", menuName = "Pawlse/Animal Encounter Data")]
public class AnimalData : ScriptableObject
{
    [Header("Animal Identity")]
    public string animalId = "milo_dog";
    public string animalName = "Milo";
    public AnimalSpecies species = AnimalSpecies.Dog;
    public string speciesSubtitle = "Stray Dog";
    public Sprite portraitSprite;
    public AudioClip vocalizationClip;

    [Header("Encounter Profile")]
    public EncounterProfileType encounterProfile = EncounterProfileType.StandardTrustBuilding;
    public bool showWarningBanner = true;
    public string warningBannerText = "Warning! Aggressive stray animal ahead";

    [Header("Trust Progression")]
    [Tooltip("Disable for injured or severely distressed animals where trust-building with treats is unsafe.")]
    public bool usesTrustProgression = true;
    public TrustState initialTrustState = TrustState.Fearful;

    [Header("Rescue Stages")]
    public RescueStageData[] stages;

    [Header("Rescue Completion")]
    public string rescueSuccessTitle = "RESCUE SUCCESSFUL!";
    [TextArea(2, 4)]
    public string rescueSuccessMessage = "Milo has been safely assisted and added to the PAWLSE shelter collection.";

    public bool HasValidStages()
    {
        return stages != null && stages.Length > 0;
    }
}
