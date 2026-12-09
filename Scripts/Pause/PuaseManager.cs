using UnityEngine;

public class PuaseManager : MonoBehaviour
{
    public GameObject menu;
    public void PauseGame()
    {
        Time.timeScale = 0f;
        if (menu != null)
        {
            menu.SetActive(true);
        }
    }
    public void ResumeGame()
    {
        Time.timeScale = 1f;
        if (menu != null)
        {
            menu.SetActive(false);
        }
    }
    public void OptionsButton()
    {
        // create the options menu
    }
    public void QuitButton()
    {
        // save the current game state before quitting
        InProgressGame.CreateFromCurrentState().SaveToPlayerPrefs();

        // return to main menu
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }
}
