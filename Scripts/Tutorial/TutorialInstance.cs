using System.Collections.Generic;
using UnityEngine;

public class TutorialInstance : MonoBehaviour
{
    public GameObject bgPanel;
    public List<GameObject> tutorialPanels;
    public GameObject currentPanel;
    public int currentPanelIndex = 0;
    public Transform canvas;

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

}
