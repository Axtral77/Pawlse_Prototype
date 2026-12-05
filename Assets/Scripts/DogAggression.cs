using UnityEngine;

public class DogAggression : MonoBehaviour
{
    [Header("Dog Settings")]
    [SerializeField] private Animator dogAnimator;
    [SerializeField] private GameObject warningIndicator;

    private bool playerNearby;
    private bool encounterControlled;

    public bool IsAggressive { get; private set; }

    private void Awake()
    {
        if (dogAnimator == null)
            dogAnimator = GetComponent<Animator>();

        SetAggressive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNearby = true;

        if (!encounterControlled)
        {
            SetAggressive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNearby = false;

        if (!encounterControlled)
        {
            SetAggressive(false);
        }
    }

    /// <summary>
    /// Allows the Animal Encounter system to take over aggression/warning states cleanly.
    /// </summary>
    public void SetEncounterControlled(bool controlled)
    {
        encounterControlled = controlled;
    }

    public void SetAggressiveState(bool aggressive)
    {
        SetAggressive(aggressive);
    }

    private void SetAggressive(bool aggressive)
    {
        IsAggressive = aggressive;

        if (dogAnimator != null)
            dogAnimator.SetBool("IsAggressive", aggressive);

        if (warningIndicator != null)
            warningIndicator.SetActive(aggressive);
    }

    public bool TryCalmDog()
    {
        if (!playerNearby || !IsAggressive)
            return false;

        SetAggressive(false);
        return true;
    }
}
