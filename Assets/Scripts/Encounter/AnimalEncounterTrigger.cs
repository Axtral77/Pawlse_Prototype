using UnityEngine;

/// <summary>
/// Attached to a stray animal GameObject with a 2D trigger Collider2D.
/// Detects player proximity, launches the encounter once, and prevents duplicate triggers.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class AnimalEncounterTrigger : MonoBehaviour
{
    [Header("Encounter Configuration")]
    [SerializeField] private AnimalData animalData;
    [SerializeField] private AnimalBehaviorController behaviorController;
    [SerializeField] private AnimalEncounterManager encounterManager;
    [SerializeField] private bool triggerOnce = true;

    private bool hasTriggered;
    private bool isCompleted;

    public bool HasTriggered => hasTriggered;
    public bool IsCompleted => isCompleted;
    public AnimalData AnimalData => animalData;

    private void Awake()
    {
        if (behaviorController == null)
        {
            behaviorController = GetComponent<AnimalBehaviorController>();
        }

        Collider2D col = GetComponent<Collider2D>();
        if (col != null && !col.isTrigger)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        TryStartEncounter(other.GetComponent<PlayerMovement>());
    }

    public bool TryStartEncounter(PlayerMovement playerMovement)
    {
        if (triggerOnce && (hasTriggered || isCompleted))
        {
            return false;
        }

        AnimalEncounterManager manager = encounterManager != null
            ? encounterManager
            : AnimalEncounterManager.Instance;

        if (manager == null)
        {
            manager = FindAnyObjectByType<AnimalEncounterManager>();
        }

        if (manager == null)
        {
            Debug.LogWarning($"[AnimalEncounterTrigger] No AnimalEncounterManager found in scene for {name}.");
            return false;
        }

        if (manager.IsEncounterActive)
        {
            return false;
        }

        if (animalData == null)
        {
            Debug.LogWarning($"[AnimalEncounterTrigger] AnimalData is not assigned on {name}.");
            return false;
        }

        bool started = manager.StartEncounter(this, animalData, behaviorController, playerMovement);
        if (started)
        {
            hasTriggered = true;
        }

        return started;
    }

    public void Configure(
        AnimalData data,
        AnimalBehaviorController behavior,
        AnimalEncounterManager manager,
        bool onlyOnce = true)
    {
        animalData = data;
        behaviorController = behavior;
        encounterManager = manager;
        triggerOnce = onlyOnce;
    }

    public void MarkCompleted()
    {
        isCompleted = true;
        hasTriggered = true;
    }

    public void ResetTriggerForTesting()
    {
        hasTriggered = false;
        isCompleted = false;
    }
}
