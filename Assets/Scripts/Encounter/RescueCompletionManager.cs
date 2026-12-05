using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks rescued animals in the PAWLSE shelter collection and handles rescue completion bookkeeping.
/// </summary>
public class RescueCompletionManager : MonoBehaviour
{
    private const string RescuedCountPrefKey = "Pawlse_RescuedCount";

    private readonly List<AnimalData> rescuedAnimals = new List<AnimalData>();
    private readonly HashSet<string> rescuedIds = new HashSet<string>();

    public IReadOnlyList<AnimalData> RescuedAnimals => rescuedAnimals;
    public int RescuedCount => rescuedAnimals.Count;

    public event Action<AnimalData, int> OnAnimalRescued;

    public bool IsRescued(string animalId)
    {
        return !string.IsNullOrEmpty(animalId) && rescuedIds.Contains(animalId);
    }

    public void RecordRescue(AnimalData animalData, AnimalBehaviorController behaviorController)
    {
        if (animalData != null)
        {
            string key = string.IsNullOrEmpty(animalData.animalId) ? animalData.animalName : animalData.animalId;
            if (!rescuedIds.Contains(key))
            {
                rescuedIds.Add(key);
                rescuedAnimals.Add(animalData);
                PlayerPrefs.SetInt(RescuedCountPrefKey, rescuedAnimals.Count);
                PlayerPrefs.Save();
            }

            Debug.Log($"[RescueCompletionManager] {animalData.animalName} safely assisted and added to PAWLSE shelter collection (Total: {rescuedAnimals.Count}).");
        }

        if (behaviorController != null)
        {
            behaviorController.PlayReaction(AnimalReactionType.RescueAssisted);
        }

        OnAnimalRescued?.Invoke(animalData, rescuedAnimals.Count);
    }

    public void ResumeGameplay(PlayerMovement playerMovement)
    {
        if (playerMovement != null)
        {
            playerMovement.SetMovementEnabled(true);
        }
    }

    public void ClearSessionRescues()
    {
        rescuedAnimals.Clear();
        rescuedIds.Clear();
    }
}
