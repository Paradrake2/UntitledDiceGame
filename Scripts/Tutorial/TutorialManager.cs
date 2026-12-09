using UnityEngine;
using System.Collections.Generic;
public class TutorialManager : MonoBehaviour
{
    public List<GameObject> tutorialPanels;
    public GameObject currentPanel;
    public Transform canvas;
    public int currentPanelIndex = 0;
    public void ShowNextPanel()
    {
        if (currentPanelIndex < tutorialPanels.Count - 1)
        {
            Destroy(currentPanel);
            currentPanel = null;
            currentPanelIndex++;
            currentPanel = Instantiate(tutorialPanels[currentPanelIndex], canvas);
        }
    }
    public void ShowPreviousPanel()
    {
        if (currentPanelIndex > 0)
        {
            currentPanelIndex--;
            Destroy(currentPanel);
            currentPanel = null;
            currentPanel = Instantiate(tutorialPanels[currentPanelIndex], canvas);
        }
    }
    public void HideTutorial()
    {
        if (tutorialPanels.Count > 0)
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
        if (tutorialPanels.Count > 0)
        {
            currentPanel = Instantiate(tutorialPanels[currentPanelIndex], canvas);
        }
    }
}
