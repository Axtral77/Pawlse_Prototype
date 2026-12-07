
using UnityEngine;

public class DogTreatInteraction : MonoBehaviour
{
    [SerializeField] private DogAggression dogAggression;

    private bool playerNearby;

    private void Awake()
    {
        if (dogAggression == null)
        {
            dogAggression = GetComponent<DogAggression>();
        }
    }

    private void Update()
    {
        if (playerNearby && Input.GetKeyDown(KeyCode.E))
        {
            GiveTreat();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = true;
            Debug.Log("Press E to give the dog a treat.");
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerNearby = false;
        }
    }

    private void GiveTreat()
    {
        if (dogAggression == null)
        {
            Debug.LogWarning("DogAggression is missing!");
            return;
        }

        if (!dogAggression.IsAggressive)
        {
            Debug.Log("The dog is already calm.");
            return;
        }

        if (TreatCounter.Instance == null ||
            !TreatCounter.Instance.UseTreat())
        {
            Debug.Log("Find a bone before approaching the dog!");
            return;
        }

        if (dogAggression.TryCalmDog())
        {
            AnimalBehaviorController behavior = GetComponent<AnimalBehaviorController>();
            if (behavior != null)
            {
                behavior.SilenceGrowlingAfterTreat();
            }
            else
            {
                AudioSource audioSource = GetComponent<AudioSource>();
                if (audioSource != null && audioSource.isPlaying)
                {
                    audioSource.Stop();
                }
            }

            Debug.Log("You gave the dog a treat. It is calm now!");
        }
    }
}
