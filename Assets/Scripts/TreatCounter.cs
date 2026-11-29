
using UnityEngine;
using TMPro;

public class TreatCounter : MonoBehaviour
{
    public static TreatCounter Instance;

    [SerializeField] private TMP_Text treatText;
    [SerializeField] private string textFormat = "x {0:D3}";

    private int treats = 0;

    public int Treats => treats;

    private void Awake()
    {
        Instance = this;
        UpdateTreatText();
    }

    public void AddTreat(int amount)
    {
        treats += amount;
        UpdateTreatText();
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
