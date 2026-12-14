using UnityEngine;
using TMPro;
public class RerollsRemaining : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI rerollsText;
    void OnEnable()
    {
        DiceManager.Instance.RerollDice += UpdateRerollsText;
    }
    void OnDisable()
    {
        DiceManager.Instance.RerollDice -= UpdateRerollsText;
    }
    void Start()
    {
        UpdateRerollsText(DiceManager.Instance != null ? DiceManager.Instance.RerollsRemaining : 0);
    }
    private void UpdateRerollsText(int rerollsRemaining)
    {
        rerollsText.text = $"{rerollsRemaining} Rerolls";
    }

}
