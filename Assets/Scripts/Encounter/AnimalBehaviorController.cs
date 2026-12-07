using System.Collections;
using UnityEngine;

/// <summary>
/// Controls a stray animal's animations, bounded audio vocalizations, and 2D world reactions during an encounter.
/// Caps growl duration so long audio clips (e.g. 60s Dog_Growl_Audio) play briefly and stop cleanly once a treat is given.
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

    [Header("Audio Limits")]
    [SerializeField] private AudioClip defaultVocalizationClip;
    [SerializeField] [Range(0f, 1f)] private float vocalizationVolume = 0.65f;
    [SerializeField] [Tooltip("Maximum seconds a growl/hiss clip is allowed to play before fading out.")]
    private float maxVocalizationDuration = 2.0f;
    [SerializeField] private float vocalizationFadeOutDuration = 0.35f;

    private Vector3 originPosition;
    private Vector3 originScale;
    private Transform playerTransform;
    private Coroutine activeReactionCoroutine;
    private Coroutine activeAudioCoroutine;
    private bool isRescued;
    private bool isGrowlingSilenced;

    public AnimalReactionType LastReaction { get; private set; } = AnimalReactionType.None;
    public bool IsRescued => isRescued;
    public bool IsGrowlingSilenced => isGrowlingSilenced;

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

        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = false;
        }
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

        if (audioSource != null)
        {
            audioSource.playOnAwake = false;
            audioSource.loop = false;
        }
    }

    public void BeginEncounter(Transform player, AudioClip overrideVocalization = null)
    {
        playerTransform = player;
        isGrowlingSilenced = false;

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

    /// <summary>
    /// Stops any active growl immediately and prevents further growling once the animal has been given a treat or calmed.
    /// </summary>
    public void SilenceGrowlingAfterTreat()
    {
        isGrowlingSilenced = true;
        StopVocalization(0.2f);
    }

    public void StopVocalization(float fadeDuration = 0.2f)
    {
        if (activeAudioCoroutine != null)
        {
            StopCoroutine(activeAudioCoroutine);
            activeAudioCoroutine = null;
        }

        if (audioSource == null || !audioSource.isPlaying)
        {
            return;
        }

        if (Application.isPlaying && gameObject.activeInHierarchy && fadeDuration > 0.01f)
        {
            activeAudioCoroutine = StartCoroutine(FadeOutAndStopAudioRoutine(fadeDuration));
        }
        else
        {
            audioSource.Stop();
            audioSource.volume = vocalizationVolume;
        }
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
                PlayBoundedVocalization();
                if (Application.isPlaying && gameObject.activeInHierarchy)
                    activeReactionCoroutine = StartCoroutine(TenseShakeRoutine());
                break;

            case AnimalReactionType.BackAway:
                SetAggressiveVisuals(true);
                SetOptionalBool("IsRetreating", true);
                PlayBoundedVocalization();
                if (Application.isPlaying && gameObject.activeInHierarchy)
                    activeReactionCoroutine = StartCoroutine(MoveRelativeToPlayerRoutine(awayFromPlayer: true, distance: backAwayDistance));
                break;

            case AnimalReactionType.ObserveCalmly:
                SetOptionalBool("IsRetreating", false);
                SetOptionalBool("IsCautious", true);
                SetAggressiveVisuals(false);
                StopVocalization(0.25f);
                break;

            case AnimalReactionType.ApproachCautiously:
                SetOptionalBool("IsRetreating", false);
                SetOptionalBool("IsCautious", true);
                SetAggressiveVisuals(false);
                StopVocalization(0.2f);
                if (Application.isPlaying && gameObject.activeInHierarchy)
                    activeReactionCoroutine = StartCoroutine(MoveRelativeToPlayerRoutine(awayFromPlayer: false, distance: cautiousApproachDistance));
                break;

            case AnimalReactionType.EatTreat:
                SilenceGrowlingAfterTreat();
                SetOptionalBool("IsRetreating", false);
                SetOptionalTrigger("EatTreat");
                SetAggressiveVisuals(false);
                if (Application.isPlaying && gameObject.activeInHierarchy)
                    activeReactionCoroutine = StartCoroutine(ApproachAndEatRoutine());
                break;

            case AnimalReactionType.Relax:
                SilenceGrowlingAfterTreat();
                SetOptionalBool("IsRetreating", false);
                SetOptionalBool("IsCautious", false);
                SetOptionalBool("IsRelaxed", true);
                SetAggressiveVisuals(false);
                if (Application.isPlaying && gameObject.activeInHierarchy)
                    activeReactionCoroutine = StartCoroutine(GentleBreathRoutine());
                break;

            case AnimalReactionType.RescueAssisted:
                isRescued = true;
                SilenceGrowlingAfterTreat();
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

    private void PlayBoundedVocalization()
    {
        if (isGrowlingSilenced || audioSource == null || defaultVocalizationClip == null)
        {
            return;
        }

        if (activeAudioCoroutine != null)
        {
            StopCoroutine(activeAudioCoroutine);
            activeAudioCoroutine = null;
        }

        audioSource.Stop();
        audioSource.clip = defaultVocalizationClip;
        audioSource.loop = false;
        audioSource.time = 0f;
        audioSource.volume = vocalizationVolume;
        audioSource.Play();

        if (Application.isPlaying && gameObject.activeInHierarchy)
        {
            activeAudioCoroutine = StartCoroutine(BoundedVocalizationRoutine());
        }
    }

    private IEnumerator BoundedVocalizationRoutine()
    {
        float holdTime = Mathf.Max(0.1f, maxVocalizationDuration - vocalizationFadeOutDuration);
        float elapsed = 0f;

        while (elapsed < holdTime)
        {
            if (isGrowlingSilenced || audioSource == null || !audioSource.isPlaying)
            {
                break;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        yield return FadeOutAndStopAudioRoutine(vocalizationFadeOutDuration);
    }

    private IEnumerator FadeOutAndStopAudioRoutine(float duration)
    {
        if (audioSource == null)
        {
            activeAudioCoroutine = null;
            yield break;
        }

        float startVolume = audioSource.volume;
        float elapsed = 0f;

        while (elapsed < duration && audioSource != null && audioSource.isPlaying)
        {
            elapsed += Time.deltaTime;
            audioSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / Mathf.Max(0.01f, duration));
            yield return null;
        }

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.volume = vocalizationVolume;
        }

        activeAudioCoroutine = null;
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
        float minX = originPosition.x - maxRetreatFromOrigin;
        float maxX = originPosition.x + maxRetreatFromOrigin;
        targetX = Mathf.Clamp(targetX, minX, maxX);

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
