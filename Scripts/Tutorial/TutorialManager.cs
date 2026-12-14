using UnityEngine;
using System.Collections.Generic;
public class TutorialManager : MonoBehaviour
{
    public GameObject currentPanel;
    public Transform canvas;
    public TutorialInstance selectedTutorial;
    public GameObject tutorialPanel; // overall tutorial panel
    public void ShowTutorialPanel()
    {
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(true);
        }
    }
    public void HideTutorialPanel()
    {
        if (tutorialPanel != null)
        {
            tutorialPanel.SetActive(false);
        }
    }
    public void ShowNextPanel()
    {
        if (selectedTutorial != null)
        {
            selectedTutorial.ShowNextPanel();
            if (currentPanel != null)
            {
                Destroy(currentPanel);
            }
            currentPanel = Instantiate(selectedTutorial.tutorialPanels[selectedTutorial.currentPanelIndex], selectedTutorial.transform);
            currentPanel.gameObject.SetActive(true);
        }
    }
    public void ShowPreviousPanel()
    {
        if (selectedTutorial != null)
        {
            selectedTutorial.ShowPreviousPanel();
            if (currentPanel != null)
            {
                Destroy(currentPanel);
            }
            currentPanel = Instantiate(selectedTutorial.tutorialPanels[selectedTutorial.currentPanelIndex], selectedTutorial.transform);
            currentPanel.gameObject.SetActive(true);
        }
    }

    
    public void HideTutorial()
    {
        if (selectedTutorial != null && selectedTutorial.tutorialPanels.Count > 0)
        {
            if (currentPanel != null)
            {
                Destroy(currentPanel);
                currentPanel = null;
            }
        }
    }
    public void ShowTutorial()
    {
        if (selectedTutorial != null && selectedTutorial.tutorialPanels.Count > 0)
        {
            selectedTutorial = Instantiate(selectedTutorial, canvas);
            currentPanel = selectedTutorial.currentPanel;
        }
    }
}
