using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// High-contrast 16-bit interactive polish for Encounter choice buttons:
/// highlights border in bright gold-tan on hover/selection, shifts label +6px right,
/// reveals the crisp pixel pointing hand on the left, and plays a subtle scale punch on click.
/// </summary>
public class EncounterChoiceHoverHighlight : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    ISelectHandler,
    IDeselectHandler,
    IPointerDownHandler
{
    [Header("Element References")]
    [SerializeField] private Button button;
    [SerializeField] private Image barBackground;
    [SerializeField] private Image borderOutline;
    [SerializeField] private Image keyBadgeBackground;
    [SerializeField] private TMP_Text keyBadgeText;
    [SerializeField] private Image handPointerIcon;
    [SerializeField] private RectTransform contentShiftTarget;
    [SerializeField] private TMP_Text labelText;

    [Header("High-Contrast Colors")]
    [SerializeField] private Color normalBgColor = new Color(0.35f, 0.22f, 0.16f, 1f);
    [SerializeField] private Color hoverBgColor = new Color(0.45f, 0.28f, 0.19f, 1f);
    [SerializeField] private Color normalBorderColor = new Color(0.72f, 0.55f, 0.37f, 0.92f);
    [SerializeField] private Color hoverBorderColor = new Color(1.00f, 0.83f, 0.42f, 1f);
    [SerializeField] private Color normalBadgeBgColor = new Color(0.20f, 0.12f, 0.09f, 1f);
    [SerializeField] private Color hoverBadgeBgColor = new Color(0.95f, 0.74f, 0.28f, 1f);
    [SerializeField] private Color normalBadgeTextColor = new Color(0.98f, 0.82f, 0.44f, 1f);
    [SerializeField] private Color hoverBadgeTextColor = new Color(0.16f, 0.09f, 0.06f, 1f);
    [SerializeField] private Color normalTextColor = new Color(1.00f, 0.97f, 0.92f, 1f);
    [SerializeField] private Color hoverTextColor = new Color(1.00f, 0.90f, 0.58f, 1f);

    [Header("Motion Settings")]
    [SerializeField] private float hoverShiftX = 6f;
    [SerializeField] private float shiftSmoothSpeed = 18f;
    [SerializeField] private float clickPunchDuration = 0.14f;

    private Vector2 baseContentPos;
    private bool basePosCaptured;
    private bool isHighlighted;
    private Coroutine punchCoroutine;

    public void Configure(
        Button btn,
        Image bg,
        Image border,
        Image badgeBg,
        TMP_Text badgeTxt,
        Image pointer,
        RectTransform shiftTarget,
        TMP_Text label)
    {
        button = btn;
        barBackground = bg;
        borderOutline = border;
        keyBadgeBackground = badgeBg;
        keyBadgeText = badgeTxt;
        handPointerIcon = pointer;
        contentShiftTarget = shiftTarget;
        labelText = label;

        CaptureBasePosition();
        SetHighlighted(false, immediate: true);
    }

    private void Awake()
    {
        CaptureBasePosition();
    }

    private void OnEnable()
    {
        CaptureBasePosition();
        transform.localScale = Vector3.one;
        SetHighlighted(false, immediate: true);
    }

    private void OnDisable()
    {
        if (punchCoroutine != null)
        {
            StopCoroutine(punchCoroutine);
            punchCoroutine = null;
        }
        transform.localScale = Vector3.one;
        SetHighlighted(false, immediate: true);
    }

    private void Update()
    {
        if (contentShiftTarget == null || !basePosCaptured)
        {
            return;
        }

        float targetX = baseContentPos.x + (isHighlighted ? hoverShiftX : 0f);
        Vector2 cur = contentShiftTarget.anchoredPosition;
        if (Mathf.Abs(cur.x - targetX) > 0.05f)
        {
            float nextX = Mathf.Lerp(cur.x, targetX, Mathf.Clamp01(Time.unscaledDeltaTime * shiftSmoothSpeed));
            contentShiftTarget.anchoredPosition = new Vector2(nextX, baseContentPos.y);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (button == null || button.interactable)
        {
            SetHighlighted(true);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHighlighted(false);
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (button == null || button.interactable)
        {
            SetHighlighted(true);
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        SetHighlighted(false);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (button == null || button.interactable)
        {
            PlayClickPunch();
        }
    }

    public void PlayClickPunch()
    {
        if (!Application.isPlaying || !gameObject.activeInHierarchy)
        {
            return;
        }

        if (punchCoroutine != null)
        {
            StopCoroutine(punchCoroutine);
        }
        punchCoroutine = StartCoroutine(ClickPunchRoutine());
    }

    public void SetHighlighted(bool highlighted, bool immediate = false)
    {
        isHighlighted = highlighted;

        if (barBackground != null)
            barBackground.color = highlighted ? hoverBgColor : normalBgColor;

        if (borderOutline != null)
            borderOutline.color = highlighted ? hoverBorderColor : normalBorderColor;

        if (keyBadgeBackground != null)
            keyBadgeBackground.color = highlighted ? hoverBadgeBgColor : normalBadgeBgColor;

        if (keyBadgeText != null)
            keyBadgeText.color = highlighted ? hoverBadgeTextColor : normalBadgeTextColor;

        if (labelText != null)
            labelText.color = highlighted ? hoverTextColor : normalTextColor;

        if (handPointerIcon != null)
            handPointerIcon.enabled = highlighted;

        if (immediate && contentShiftTarget != null && basePosCaptured)
        {
            contentShiftTarget.anchoredPosition = new Vector2(
                baseContentPos.x + (highlighted ? hoverShiftX : 0f),
                baseContentPos.y);
        }
    }

    private void CaptureBasePosition()
    {
        if (!basePosCaptured && contentShiftTarget != null)
        {
            baseContentPos = contentShiftTarget.anchoredPosition;
            basePosCaptured = true;
        }
    }

    private IEnumerator ClickPunchRoutine()
    {
        float half = Mathf.Max(0.03f, clickPunchDuration * 0.5f);
        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            float s = Mathf.Lerp(1f, 0.96f, t);
            transform.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            float s = Mathf.Lerp(0.96f, 1.02f, t);
            transform.localScale = new Vector3(s, s, 1f);
            yield return null;
        }

        transform.localScale = Vector3.one;
        punchCoroutine = null;
    }
}
