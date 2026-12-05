using UnityEngine;
using UnityEngine.SceneManagement;

public class StairsGameOverMenu : MonoBehaviour
{
    public void TryAgain()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void BackToMap()
    {
        StairsGameManager gameManager = FindAnyObjectByType<StairsGameManager>();
        if (gameManager != null)
        {
            gameManager.QuitToMap();
        }
    }
}
