using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Scene Configuration")]
    [Tooltip("Enter the exact name of the scene to load")]
    [SerializeField] private string gameSceneName = "GameScreen";

    public void OnNewGameClicked()
    {
        // Fresh start: Clear any previous session flags if needed
        PlayerPrefs.SetInt("IsLoadingSave", 0);
        PlayerPrefs.Save();

        SceneManager.LoadScene(gameSceneName);
    }

    public void OnLoadGameClicked()
    {
        // Check if save data exists (example using PlayerPrefs or your save system)
        if (PlayerPrefs.HasKey("SaveExists"))
        {
            Debug.Log("Loading existing save data...");
            PlayerPrefs.SetInt("IsLoadingSave", 1);
            PlayerPrefs.Save();
            SceneManager.LoadScene(gameSceneName);
        }
        else
        {
            Debug.LogWarning("No save data found to load!");
            // Optional: If no save exists yet during development, load the game anyway:
            SceneManager.LoadScene(gameSceneName);
        }
    }

    public void OnQuitClicked()
    {
        Debug.Log("Game Quit!");
        Application.Quit();
    }
}