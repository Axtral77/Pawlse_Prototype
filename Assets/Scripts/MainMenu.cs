using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Scene Configuration")]
    [Tooltip("The opening cutscene / intro scene")]
    [SerializeField] private string nextSceneName = "OpeningScene";

    public void OnNewGameClicked()
    {
        if (LoadingManager.Instance != null)
        {
            LoadingManager.Instance.LoadScene(nextSceneName);
        }
        else
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    public void OnLoadGameClicked()
    {
        // Direct jump to game if save file exists
        if (LoadingManager.Instance != null)
        {
            LoadingManager.Instance.LoadScene("GameScreen");
        }
        else
        {
            SceneManager.LoadScene("GameScreen");
        }
    }

    public void OnQuitClicked()
    {
        Debug.Log("Game Quit!");
        Application.Quit();
    }
}
