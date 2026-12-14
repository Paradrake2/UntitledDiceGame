using UnityEngine;

public class TutorialSelector : MonoBehaviour
{
    public TutorialManager tutorialManager;
    public TutorialInstance selectedTutorial;
    public void SelectTutorial()
    {
        if (tutorialManager.selectedTutorial != null)
            Destroy(tutorialManager.selectedTutorial.gameObject);
        tutorialManager.selectedTutorial = selectedTutorial;
        tutorialManager.ShowTutorial();
    }
}
