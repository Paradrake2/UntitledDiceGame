using System;
using UnityEngine;

public class DiceManager : MonoBehaviour
{
    public event Action<int> RerollDice;
    public static DiceManager Instance { get; private set; }

    public DiceManagerUI diceManagerUI;
    [SerializeField] private int diceCount = 3;
    [SerializeField] private int rerollsPerTurn = 3;
    [SerializeField] private Sprite diceSprite1;
    [SerializeField] private Sprite diceSprite2;
    [SerializeField] private Sprite diceSprite3;
    [SerializeField] private Sprite diceSprite4;
    [SerializeField] private Sprite diceSprite5;
    [SerializeField] private Sprite diceSprite6;
    /// <summary>
    /// Multiplier applied to a card's effect when N dice show the same face value.
    /// Index 1 = one matching die (no bonus), index 2 = pair, index 3 = triple, etc.
    /// </summary>
    [SerializeField] private float[] duplicateMultipliers = { 0f, 1f, 1.1f, 1.25f, 1.5f, 1.75f, 2f };

    /// <summary>
    /// Special combination patterns (e.g. Straight, Full House). Checked in order before the
    /// count-based table — the first pattern that matches the current roll takes priority.
    /// </summary>
    [SerializeField] private DicePattern[] specialPatterns;

    /// <summary>Number of faces on the secondary die (e.g. 6 for D6, 20 for D20).</summary>
    [SerializeField] private int secondaryDieFaces = 6;

    [SerializeField] private int[] diceValues;
    private int rerollsRemaining;
    private bool diceFinalized;
    private bool rollStartedThisTurn;
    private int secondaryDieValue;
    public int RerollsRemaining => rerollsRemaining;
    public int DiceCount => diceValues != null && diceValues.Length > 0 ? diceValues.Length :
        diceCount + (UpgradeManager.Instance != null ? UpgradeManager.Instance.GetTotalInt(UpgradeType.ExtraDice) : 0);
    public bool DiceFinalized => diceFinalized;
    public bool CanRollThisTurn => !rollStartedThisTurn;
    /// <summary>The result of the most recent RollSecondaryDie() call. 0 if never rolled.</summary>
    public int SecondaryDieValue => secondaryDieValue;

    /// <summary>Fired when the player accepts the dice or exhausts all rerolls.</summary>
    public event Action<int[]> OnDiceFinalized;
    /// <summary>Fired every time RollSecondaryDie() is called, passing the new result.</summary>
    public event Action<int> OnSecondaryDieRolled;
    /// <summary>Fired when a die is rerolled, so all dice can update their multipliers.</summary>
    public event Action OnDieRerolled;
    public event Action RollStateChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    public void ResetTurnRollState()
    {
        rollStartedThisTurn = false;
        diceFinalized = false;
        diceValues = new int[0];
        rerollsRemaining = rerollsPerTurn + (UpgradeManager.Instance != null
            ? UpgradeManager.Instance.GetTotalInt(UpgradeType.ExtraRerolls) : 0);
        RerollDice?.Invoke(rerollsRemaining);
        diceManagerUI?.ClearDiceUI();
        RollStateChanged?.Invoke();
    }

    /// <summary>Roll all dice when the player clicks Roll.</summary>
    public void StartRoll()
    {
        if (rollStartedThisTurn)
        {
            Debug.Log("Dice roll already used this turn.");
            return;
        }

        int extraDice    = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetTotalInt(UpgradeType.ExtraDice)    : 0;
        int extraRerolls = UpgradeManager.Instance != null ? UpgradeManager.Instance.GetTotalInt(UpgradeType.ExtraRerolls) : 0;

        rollStartedThisTurn = true;
        diceValues = new int[diceCount + extraDice];
        rerollsRemaining = rerollsPerTurn + extraRerolls;
        RerollDice?.Invoke(rerollsRemaining);
        diceFinalized = false;

        for (int i = 0; i < diceValues.Length; i++)
            diceValues[i] = RollSingle();
        diceManagerUI?.UpdateDiceUI(GetValues());
        RollStateChanged?.Invoke();
    }

    /// <summary>Reroll one die by its 0-based index. Consumes one reroll opportunity.</summary>
    public void RerollDie(int index)
    {
        if (!rollStartedThisTurn || diceFinalized) return;
        if (rerollsRemaining <= 0) return;
        if (index < 0 || index >= diceValues.Length) return;

        diceValues[index] = RollSingle();
        rerollsRemaining--;
        RerollDice?.Invoke(rerollsRemaining);
        OnDieRerolled?.Invoke();
        RollStateChanged?.Invoke();

        if (rerollsRemaining <= 0)
            FinalizeDice();
    }

    /// <summary>Player chooses to stop rerolling and accept the current dice.</summary>
    public void AcceptDice()
    {
        if (!rollStartedThisTurn || diceFinalized) return;
        FinalizeDice();
    }

    /// <summary>Returns a copy of the current dice values.</summary>
    public int[] GetValues() => diceValues != null ? (int[])diceValues.Clone() : new int[0];

    /// <summary>
    /// Returns the multiplier for the given face value based on how many dice currently show it.
    /// Special patterns are checked first; falls back to the count-based duplicateMultipliers table.
    /// </summary>
    public float GetMultiplierForValue(int faceValue)
    {
        if (specialPatterns != null)
        {
            foreach (DicePattern pattern in specialPatterns)
            {
                if (pattern != null && pattern.Matches(diceValues))
                    return ApplyCombinationUpgrade(pattern.GetMultiplierForValue(faceValue, diceValues));
            }
        }

        int count = 0;
        foreach (int v in diceValues)
            if (v == faceValue) count++;

        int clampedCount = Mathf.Clamp(count, 0, duplicateMultipliers.Length - 1);
        return ApplyCombinationUpgrade(duplicateMultipliers[clampedCount]);
    }

    private float ApplyCombinationUpgrade(float multiplier)
    {
        float bonus = UpgradeManager.Instance != null
            ? UpgradeManager.Instance.GetTotalFloat(UpgradeType.DiceCombinationBonus) : 0f;
        return multiplier > 1f ? 1f + (multiplier - 1f) * (1f + bonus) : multiplier;
    }

    public DiceSaveData CaptureState() => new DiceSaveData
    {
        values = GetValues(), rerollsRemaining = rerollsRemaining,
        finalized = diceFinalized, rollStarted = rollStartedThisTurn,
        secondaryValue = secondaryDieValue
    };

    public void RestoreState(DiceSaveData saved)
    {
        if (saved == null) return;
        diceValues = saved.rollStarted && saved.values != null ? (int[])saved.values.Clone() : new int[0];
        rerollsRemaining = Mathf.Max(0, saved.rerollsRemaining);
        diceFinalized = saved.finalized;
        rollStartedThisTurn = saved.rollStarted;
        secondaryDieValue = saved.secondaryValue;
        RefreshDisplay();
    }

    public void RefreshDisplay(bool showDice = true)
    {
        RerollDice?.Invoke(rerollsRemaining);
        // Restore display without finalizing again or incrementing achievements.
        if (showDice && rollStartedThisTurn) diceManagerUI?.UpdateDiceUI(GetValues());
        else diceManagerUI?.ClearDiceUI();
        if (secondaryDieValue > 0) OnSecondaryDieRolled?.Invoke(secondaryDieValue);
        RollStateChanged?.Invoke();
    }

    private void FinalizeDice()
    {
        diceFinalized = true;
        OnDiceFinalized?.Invoke(GetValues());
        RollStateChanged?.Invoke();
        
        
        Debug.Log("Dice finalized: " + string.Join(", ", diceValues));
    }

    /// <summary>
    /// Rolls the secondary die (1 to secondaryDieFaces), stores the result, and fires OnSecondaryDieRolled.
    /// Cards and enemies can call DiceManager.Instance.RollSecondaryDie() to use it.
    /// </summary>
    public int RollSecondaryDie()
    {
        secondaryDieValue = UnityEngine.Random.Range(1, secondaryDieFaces + 1);
        Debug.Log($"Secondary die rolled: {secondaryDieValue}");
        OnSecondaryDieRolled?.Invoke(secondaryDieValue);
        return secondaryDieValue;
    }

    public int GetDieValue(int index)
    {
        if (diceValues == null || index < 0 || index >= diceValues.Length)
        {
            Debug.LogError("Invalid die index: " + index);
            return -1; // Return an invalid value to indicate an error
        }
        return diceValues[index];
    }
    private int RollSingle() => UnityEngine.Random.Range(1, 7);
    public Sprite GetDiceSprite(int value)
    {
        return value switch
        {
            1 => diceSprite1,
            2 => diceSprite2,
            3 => diceSprite3,
            4 => diceSprite4,
            5 => diceSprite5,
            6 => diceSprite6,
            _ => null
        };
    }
}

[System.Serializable]
public class DiceSaveData
{
    public int[] values;
    public int rerollsRemaining;
    public bool finalized;
    public bool rollStarted;
    public int secondaryValue;
}
