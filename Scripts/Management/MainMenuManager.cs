using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuManager : MonoBehaviour
{
    [SerializeField] private GameObject StartGameButton;
    [SerializeField] private GameObject ContinueGameButton;
    [SerializeField] private GameObject QuitGameButton;
    [SerializeField] private Transform upgradePanel;
    [SerializeField] private Transform achievementPanel;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    public void StartGame()
    {
        InProgressGame.ClearSave();
        Time.timeScale = 1f;
        SceneManager.LoadScene("Game");
    }

    public void ContinueGame()
    {
        if (!InProgressGame.HasSave())
        {
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene("Game");
    }

    public void OpenUpgradePanel()
    {

    }

    public void OpenAchievementPanel()
    {

    }

    private void Start()
    {
        RefreshContinueButton();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RefreshContinueButton();
    }

    private void RefreshContinueButton()
    {
        if (ContinueGameButton != null)
        {
            ContinueGameButton.SetActive(InProgressGame.HasSave());
        }
    }
}
