using System;
using UnityEngine;
using TMPro;

public class TreatCounter : MonoBehaviour
{
    public static TreatCounter Instance;

    [SerializeField] private TMP_Text treatText;
    [SerializeField] private string textFormat = "x {0:D3}";

    private int treats = 0;

    public int Treats => treats;

    public event Action<int> OnTreatsChanged;

    private void Awake()
    {
        Instance = this;
        UpdateTreatText();
        OnTreatsChanged?.Invoke(treats);
    }

    public bool HasTreats(int amount = 1)
    {
        return treats >= amount;
    }

    public void AddTreat(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        treats += amount;
        UpdateTreatText();
        OnTreatsChanged?.Invoke(treats);
    }

    public bool UseTreat()
    {
        if (treats <= 0)
        {
            Debug.Log("You don't have any treats!");
            return false;
        }

        treats--;
        UpdateTreatText();
        OnTreatsChanged?.Invoke(treats);
        return true;
    }

    private void UpdateTreatText()
    {
        if (treatText != null)
        {
            treatText.text = string.Format(textFormat, treats);
        }
    }
}
