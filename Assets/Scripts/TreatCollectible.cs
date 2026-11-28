
using UnityEngine;

public class TreatCollectible : MonoBehaviour
{
    [SerializeField] private int treatValue = 1;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (TreatCounter.Instance != null)
            {
                TreatCounter.Instance.AddTreat(treatValue);
            }

            Destroy(gameObject);
        }
    }
}
