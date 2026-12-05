using UnityEngine;

public struct RescueDecisionResult
{
    public bool isValid;
    public bool isCorrect;
    public bool consumedTreat;
    public bool lackedTreat;
    public string feedbackTitle;
    public string feedbackMessage;
    public AnimalReactionType reactionToPlay;
    public string playerAnimationTrigger;
    public TrustState resultingTrustState;
}

/// <summary>
/// Evaluates player rescue choices, updates treat inventory & trust progression, and computes feedback.
/// </summary>
public class RescueDecisionManager : MonoBehaviour
{
    public RescueDecisionResult EvaluateChoice(
        RescueStageData stage,
        int choiceIndex,
        TreatCounter treatCounter,
        TrustManager trustManager)
    {
        RescueDecisionResult result = new RescueDecisionResult
        {
            isValid = false,
            resultingTrustState = trustManager != null ? trustManager.CurrentState : TrustState.Fearful
        };

        if (stage == null || stage.choices == null || choiceIndex < 0 || choiceIndex >= stage.choices.Length)
        {
            Debug.LogWarning("[RescueDecisionManager] Invalid stage or choice index.");
            return result;
        }

        RescueChoiceData choice = stage.choices[choiceIndex];
        if (choice == null)
        {
            return result;
        }

        result.isValid = true;
        result.isCorrect = choice.isCorrect;
        result.feedbackTitle = !string.IsNullOrEmpty(choice.feedbackTitle)
            ? choice.feedbackTitle
            : (choice.isCorrect ? "Good Decision!" : "Think Safely!");
        result.feedbackMessage = choice.feedbackMessage;
        result.reactionToPlay = choice.animalReaction;
        result.playerAnimationTrigger = choice.playerAnimationTrigger;

        // Handle treat consumption safely without soft-locking when the player has 0 treats.
        if (choice.consumesTreat)
        {
            if (treatCounter != null && treatCounter.HasTreats(1))
            {
                result.consumedTreat = treatCounter.UseTreat();
            }
            else
            {
                result.lackedTreat = true;
                if (!string.IsNullOrEmpty(choice.noTreatFeedbackMessage))
                {
                    result.feedbackMessage = choice.noTreatFeedbackMessage;
                }

                // If player had no treat to eat, switch EatTreat to ObserveCalmly so visuals stay accurate.
                if (result.reactionToPlay == AnimalReactionType.EatTreat)
                {
                    result.reactionToPlay = AnimalReactionType.ObserveCalmly;
                }
            }
        }

        if (trustManager != null && trustManager.IsTrustApplicable && choice.trustDelta != 0)
        {
            result.resultingTrustState = trustManager.ModifyTrust(choice.trustDelta);
        }

        return result;
    }
}
