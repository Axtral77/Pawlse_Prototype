using System;
using UnityEngine;

/// <summary>
/// Tracks an animal's gameplay trust progression during an encounter.
/// Note: Trust states are a gameplay indicator of comfort, never proof an unfamiliar animal is safe to touch.
/// </summary>
public class TrustManager : MonoBehaviour
{
    public TrustState CurrentState { get; private set; } = TrustState.Fearful;
    public bool IsTrustApplicable { get; private set; } = true;

    public event Action<TrustState, float, bool> OnTrustChanged;

    public void Initialize(TrustState initialState, bool applicable)
    {
        CurrentState = initialState;
        IsTrustApplicable = applicable;
        NotifyChanged();
    }

    public TrustState ModifyTrust(int delta)
    {
        if (!IsTrustApplicable || delta == 0)
        {
            return CurrentState;
        }

        int currentIndex = (int)CurrentState;
        int minIndex = (int)TrustState.Fearful;
        int maxIndex = (int)TrustState.MoreComfortable;
        int clamped = Mathf.Clamp(currentIndex + delta, minIndex, maxIndex);

        CurrentState = (TrustState)clamped;
        NotifyChanged();
        return CurrentState;
    }

    public void SetTrustState(TrustState newState)
    {
        if (!IsTrustApplicable)
        {
            return;
        }

        CurrentState = newState;
        NotifyChanged();
    }

    public float GetNormalizedProgress()
    {
        switch (CurrentState)
        {
            case TrustState.Fearful:
                return 0.25f;
            case TrustState.Cautious:
                return 0.50f;
            case TrustState.CalmingDown:
                return 0.75f;
            case TrustState.MoreComfortable:
                return 1.0f;
            default:
                return 0.25f;
        }
    }

    public static string GetDisplayLabel(TrustState state)
    {
        switch (state)
        {
            case TrustState.Fearful:
                return "FEARFUL";
            case TrustState.Cautious:
                return "CAUTIOUS";
            case TrustState.CalmingDown:
                return "CALMING DOWN";
            case TrustState.MoreComfortable:
                return "MORE COMFORTABLE";
            default:
                return "FEARFUL";
        }
    }

    public static Color GetStateColor(TrustState state)
    {
        switch (state)
        {
            case TrustState.Fearful:
                return new Color(0.84f, 0.28f, 0.24f, 1f); // Red-coral
            case TrustState.Cautious:
                return new Color(0.92f, 0.62f, 0.22f, 1f); // Warm amber
            case TrustState.CalmingDown:
                return new Color(0.86f, 0.78f, 0.28f, 1f); // Soft gold
            case TrustState.MoreComfortable:
                return new Color(0.32f, 0.74f, 0.42f, 1f); // Calm green
            default:
                return Color.white;
        }
    }

    private void NotifyChanged()
    {
        OnTrustChanged?.Invoke(CurrentState, GetNormalizedProgress(), IsTrustApplicable);
    }
}
