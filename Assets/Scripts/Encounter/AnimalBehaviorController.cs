using System.Collections;
using UnityEngine;

/// <summary>
/// Controls a stray animal's animations, audio vocalizations, and 2D world reactions during an encounter.
/// Integrates safely with existing DogAggression and Animator controllers.
/// </summary>
public class AnimalBehaviorController : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private DogAggression dogAggression;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private GameObject warningIndicator;

    [Header("Orientation & Movement")]
    [Tooltip("True if the default unflipped sprite faces right.")]
    [SerializeField] private bool spriteFacesRightByDefault = true;
    [SerializeField] private float backAwayDistance = 0.75f;
    [SerializeField] private float cautiousApproachDistance = 0.55f;
    [SerializeField] private float maxRetreatFromOrigin = 2.0f;
    [SerializeField] private float reactionMoveDuration = 0.45f;

    [Header("Audio")]
    [SerializeField] private AudioClip defaultVocalizationClip;

    private Vector3 originPosition;
    private Vector3 originScale;
    private Transform playerTransform;
    private Coroutine activeReactionCoroutine;
    private bool isRescued;

    public AnimalReactionType LastReaction { get; private set; } = AnimalReactionType.None;
    public bool IsRescued => isRescued;

    private void Awake()
    {
        originPosition = transform.position;
        originScale = transform.localScale;

        if (animator == null)
            animator = GetComponent<Animator>();

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (dogAggression == null)
            dogAggression = GetComponent<DogAggression>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    public void Configure(
        Animator anim,
        SpriteRenderer sr,
        DogAggression agg,
        AudioSource audio,
        GameObject warning,
        AudioClip vocalization,
        bool facesRightByDefault = true)
    {
        animator = anim;
        spriteRenderer = sr;
        dogAggression = agg;
        audioSource = audio;
        warningIndicator = warning;
        defaultVocalizationClip = vocalization;
        spriteFacesRightByDefault = facesRightByDefault;
    }

    public void BeginEncounter(Transform player, AudioClip overrideVocalization = null)
    {
        playerTransform = player;
        if (overrideVocalization != null)
        {
            defaultVocalizationClip = overrideVocalization;
        }

        if (dogAggression != null)
        {
            dogAggression.SetEncounterControlled(true);
        }

        FacePlayer();
    }

    public void PlayReaction(AnimalReactionType reaction)
    {
        LastReaction = reaction;

        if (activeReactionCoroutine != null)
        {
            StopCoroutine(activeReactionCoroutine);
            activeReactionCoroutine = null;
        }

        transform.localScale = originScale;
        FacePlayer();

        switch (reaction)
        {
            case AnimalReactionType.GrowlOrHiss:
                SetAggressiveVisuals(true);
                PlayVocalization();
                if (Application.isPlaying && gameObject.activeInHierarchy)
                    activeReactionCoroutine = StartCoroutine(TenseShakeRoutine());
                break;

            case AnimalReactionType.BackAway:
                SetAggressiveVisuals(true);
                SetOptionalBool("IsRetreating", true);
                PlayVocalization();
                if (Application.isPlaying && gameObject.activeInHierarchy)
                    activeReactionCoroutine = StartCoroutine(MoveRelativeToPlayerRoutine(awayFromPlayer: true, distance: backAwayDistance));
                break;

            case AnimalReactionType.ObserveCalmly:
                SetOptionalBool("IsRetreating", false);
                SetOptionalBool("IsCautious", true);
                SetAggressiveVisuals(false);
                break;

            case AnimalReactionType.ApproachCautiously:
                SetOptionalBool("IsRetreating", false);
                SetOptionalBool("IsCautious", true);
                SetAggressiveVisuals(false);
                if (Application.isPlaying && gameObject.activeInHierarchy)
                    activeReactionCoroutine = StartCoroutine(MoveRelativeToPlayerRoutine(awayFromPlayer: false, distance: cautiousApproachDistance));
                break;

            case AnimalReactionType.EatTreat:
                SetOptionalBool("IsRetreating", false);
                SetOptionalTrigger("EatTreat");
                SetAggressiveVisuals(false);
                if (Application.isPlaying && gameObject.activeInHierarchy)
                    activeReactionCoroutine = StartCoroutine(ApproachAndEatRoutine());
                break;

            case AnimalReactionType.Relax:
                SetOptionalBool("IsRetreating", false);
                SetOptionalBool("IsCautious", false);
                SetOptionalBool("IsRelaxed", true);
                SetAggressiveVisuals(false);
                if (Application.isPlaying && gameObject.activeInHierarchy)
                    activeReactionCoroutine = StartCoroutine(GentleBreathRoutine());
                break;

            case AnimalReactionType.RescueAssisted:
                isRescued = true;
                SetOptionalBool("IsRetreating", false);
                SetOptionalBool("IsRelaxed", true);
                SetAggressiveVisuals(false);
                if (warningIndicator != null)
                    warningIndicator.SetActive(false);
                break;

            case AnimalReactionType.None:
            default:
                break;
        }
    }

    public void FacePlayer()
    {
        if (playerTransform == null || spriteRenderer == null)
        {
            return;
        }

        bool playerIsOnLeft = playerTransform.position.x < transform.position.x;
        spriteRenderer.flipX = spriteFacesRightByDefault ? playerIsOnLeft : !playerIsOnLeft;
    }

    private void SetAggressiveVisuals(bool aggressive)
    {
        if (dogAggression != null)
        {
            dogAggression.SetAggressiveState(aggressive);
        }
        else
        {
            SetOptionalBool("IsAggressive", aggressive);

            if (warningIndicator != null)
            {
                warningIndicator.SetActive(aggressive);
            }
        }
    }

    private void PlayVocalization()
    {
        if (audioSource != null && defaultVocalizationClip != null)
        {
            audioSource.PlayOneShot(defaultVocalizationClip);
        }
    }

    private IEnumerator TenseShakeRoutine()
    {
        Vector3 startPos = transform.position;
        float elapsed = 0f;
        const float duration = 0.35f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float offset = Mathf.Sin(elapsed * 45f) * 0.06f;
            transform.position = new Vector3(startPos.x + offset, startPos.y, startPos.z);
            yield return null;
        }

        transform.position = startPos;
        activeReactionCoroutine = null;
    }

    private IEnumerator MoveRelativeToPlayerRoutine(bool awayFromPlayer, float distance)
    {
        Vector3 startPos = transform.position;
        float dirSign = 1f;

        if (playerTransform != null)
        {
            float awayDir = transform.position.x >= playerTransform.position.x ? 1f : -1f;
            dirSign = awayFromPlayer ? awayDir : -awayDir;
        }

        float targetX = startPos.x + (dirSign * distance);

        // Clamp retreat so the animal does not walk off-screen
        float minX = originPosition.x - maxRetreatFromOrigin;
        float maxX = originPosition.x + maxRetreatFromOrigin;
        targetX = Mathf.Clamp(targetX, minX, maxX);

        // Keep a safe minimum gap from the player when approaching cautiously
        if (!awayFromPlayer && playerTransform != null)
        {
            float safeGap = 2.2f;
            if (Mathf.Abs(targetX - playerTransform.position.x) < safeGap)
            {
                float side = transform.position.x >= playerTransform.position.x ? 1f : -1f;
                targetX = playerTransform.position.x + (side * safeGap);
            }
        }

        Vector3 targetPos = new Vector3(targetX, startPos.y, startPos.z);
        float elapsed = 0f;

        while (elapsed < reactionMoveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / reactionMoveDuration);
            transform.position = Vector3.Lerp(startPos, targetPos, t);
            yield return null;
        }

        transform.position = targetPos;
        activeReactionCoroutine = null;
    }

    private IEnumerator ApproachAndEatRoutine()
    {
        yield return MoveRelativeToPlayerRoutine(awayFromPlayer: false, distance: cautiousApproachDistance);

        // Subtle head-dip scale pulse to visually convey eating the treat
        Vector3 dippedScale = new Vector3(originScale.x * 1.04f, originScale.y * 0.92f, originScale.z);
        for (int i = 0; i < 2; i++)
        {
            transform.localScale = dippedScale;
            yield return new WaitForSeconds(0.16f);
            transform.localScale = originScale;
            yield return new WaitForSeconds(0.16f);
        }

        activeReactionCoroutine = null;
    }

    private IEnumerator GentleBreathRoutine()
    {
        Vector3 relaxedScale = new Vector3(originScale.x * 1.03f, originScale.y * 0.97f, originScale.z);
        float elapsed = 0f;
        const float duration = 0.5f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Sin((elapsed / duration) * Mathf.PI);
            transform.localScale = Vector3.Lerp(originScale, relaxedScale, t);
            yield return null;
        }

        transform.localScale = originScale;
        activeReactionCoroutine = null;
    }

    private void SetOptionalBool(string paramName, bool value)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == paramName && param.type == AnimatorControllerParameterType.Bool)
            {
                animator.SetBool(paramName, value);
                return;
            }
        }
    }

    private void SetOptionalTrigger(string paramName)
    {
        if (animator == null || animator.runtimeAnimatorController == null)
        {
            return;
        }

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == paramName && param.type == AnimatorControllerParameterType.Trigger)
            {
                animator.SetTrigger(paramName);
                return;
            }
        }
    }
}
