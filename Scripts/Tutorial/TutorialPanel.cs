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
        tutorialManager.ShowNextPanel();
        UpdatePageNumber();
    }
    public void PreviousPanel()
    {
        tutorialManager.ShowPreviousPanel();
        UpdatePageNumber();
    }
    private void UpdatePageNumber()
    {
        if (pageNumber != null && tutorialManager != null)
        {
            pageNumber.text = (tutorialManager.currentPanelIndex + 1).ToString() + "/" + tutorialManager.tutorialPanels.Count.ToString();
        }
    }
}
