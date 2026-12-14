using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class TutorialPanel : MonoBehaviour
{
    public TutorialManager tutorialManager;
    public Button nextButton;
    public Button previousButton;
    public TextMeshProUGUI pageNumber;
    void Start()
    {
        nextButton.onClick.AddListener(() => NextPanel());
        previousButton.onClick.AddListener(() => PreviousPanel());
    }
    public void NextPanel()
    {
        tutorialManager.selectedTutorial.ShowNextPanel();
        UpdatePageNumber();
    }
    public void PreviousPanel()
    {
        tutorialManager.selectedTutorial.ShowPreviousPanel();
        UpdatePageNumber();
    }
    private void UpdatePageNumber()
    {
        if (pageNumber != null && tutorialManager != null)
        {
            pageNumber.text = (tutorialManager.selectedTutorial.currentPanelIndex + 1).ToString() + "/" + tutorialManager.selectedTutorial.tutorialPanels.Count.ToString();
        }
    }
}
