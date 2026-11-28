
using UnityEngine;

public class DogAggression : MonoBehaviour
{
    [Header("Dog Settings")]
    [SerializeField] private Animator dogAnimator;
    [SerializeField] private GameObject warningIndicator;

    private bool playerNearby;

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
        SetAggressive(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNearby = false;
        SetAggressive(false);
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
