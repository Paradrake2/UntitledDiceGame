using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class AchievementSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Achievement achievement;
    [SerializeField] private AchievementMenuUI achievementMenuUI;
    private AchievementManager subscribedManager;

    private void OnEnable()
    {
        Subscribe();
        RefreshUnlockedAppearance();
    }

    private void OnDisable()
    {
        if (subscribedManager != null) subscribedManager.OnAchievementUnlocked -= OnUnlocked;
        subscribedManager = null;
    }

    private void Subscribe()
    {
        if (subscribedManager != null || AchievementManager.Instance == null) return;
        subscribedManager = AchievementManager.Instance;
        subscribedManager.OnAchievementUnlocked += OnUnlocked;
    }

    private void OnUnlocked(Achievement unlocked)
    {
        if (unlocked == achievement) RefreshUnlockedAppearance();
    }
    public void SetAchievement(Achievement achievement, AchievementMenuUI achievementMenuUI)
    {
        this.achievement = achievement;
        iconImage.sprite = achievement.Icon;
        this.achievementMenuUI = achievementMenuUI;
        this.backgroundImage.color = achievement.BgColor;
        Subscribe();
        RefreshUnlockedAppearance();
    }
    private void RefreshUnlockedAppearance()
    {
        if (achievement == null || iconImage == null) return;
        bool unlocked = AchievementManager.Instance != null
            ? AchievementManager.Instance.IsUnlocked(achievement) : achievement.IsUnlocked;
        if (unlocked)
        {
            // Show unlocked state (e.g., change icon color, show a checkmark, etc.)
            iconImage.color = Color.white; // Example: set to normal color
        }
        else
        {
            // Show locked state (e.g., grayscale the icon, show a lock icon, etc.)
            iconImage.color = Color.gray; // Example: set to gray
        }
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        // show tooltip with achievement description
        achievementMenuUI.ShowAchievementDescription(achievement);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // hide tooltip
        achievementMenuUI.ShowAchievementDescription(null);
    }
}
