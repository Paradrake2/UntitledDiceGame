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
        CombatManager.Instance?.SaveProgress();

        // return to main menu
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }
}
