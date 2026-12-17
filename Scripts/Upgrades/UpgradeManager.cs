using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persistent singleton that owns gem currency and all purchased upgrade levels.
/// Data is saved to PlayerPrefs so it survives between sessions.
/// Place this on a GameObject in a persistent scene (or use DontDestroyOnLoad).
/// </summary>
public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [SerializeField] private Upgrade[] availableUpgrades;

    /// <summary>Fired whenever a gem upgrade is successfully purchased.</summary>
    public static event Action OnUpgradePurchased;

    [SerializeField] private int gems;
    private readonly Dictionary<string, int> purchasedLevels = new Dictionary<string, int>();

    public int Gems => gems;
    public Upgrade[] AvailableUpgrades => availableUpgrades;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    // ── Querying ──────────────────────────────────────────────────────────────

    public int GetLevel(Upgrade upgrade)
    {
        return purchasedLevels.TryGetValue(upgrade.UpgradeName, out int level) ? level : 0;
    }

    public bool CanPurchase(Upgrade upgrade)
    {
        if (upgrade == null) return false;
        int level = GetLevel(upgrade);
        return level < upgrade.MaxLevel && gems >= upgrade.GemCostForNextLevel(level);
    }

    /// <summary>
    /// Sum of (valuePerLevel * purchasedLevel) across all upgrades of the given type, rounded to int.
    /// Use for whole-number stats: damage bonus, damage reduction, extra dice, extra rerolls, revives, health bonus, shield bonus, gems bonus, health regen, shield regen.
    /// </summary>
    public int GetTotalInt(UpgradeType type)
    {
        int total = 0;
        if (availableUpgrades == null) return total;
        foreach (Upgrade upgrade in availableUpgrades)
        {
            if (upgrade != null && upgrade.UpgradeType == type)
                total += Mathf.RoundToInt(upgrade.ValuePerLevel * GetLevel(upgrade));
        }
        return total;
    }
    /// <summary>
    /// Sum of (valuePerLevel * purchasedLevel) across all upgrades of the given type.
    /// Use for fractional stats: shop discount (0–1 range).
    /// </summary>
    public float GetTotalFloat(UpgradeType type)
    {
        float total = 0f;
        if (availableUpgrades == null) return total;
        foreach (Upgrade upgrade in availableUpgrades)
        {
            if (upgrade != null && upgrade.UpgradeType == type)
                total += upgrade.ValuePerLevel * GetLevel(upgrade);
        }
        return total;
    }

    public int GetDiscountedShopCost(int baseCost)
    {
        float discount = Mathf.Clamp01(GetTotalFloat(UpgradeType.ShopDiscount));
        return Mathf.Max(0, Mathf.CeilToInt(baseCost * (1f - discount)));
    }

    // ── Purchasing ────────────────────────────────────────────────────────────

    /// <summary>Attempts to purchase the next level of an upgrade. Returns true on success.</summary>
    public bool TryPurchase(Upgrade upgrade)
    {
        if (!CanPurchase(upgrade)) return false;

        int level = GetLevel(upgrade);
        gems -= upgrade.GemCostForNextLevel(level);
        purchasedLevels[upgrade.UpgradeName] = level + 1;
        OnUpgradePurchased?.Invoke();
        Save();
        return true;
    }

    // ── Gem management ────────────────────────────────────────────────────────

    public void AddGems(int amount)
    {
        gems += amount;
        Save();
    }

    public void ClearUpgradeSave()
    {
        var names = new HashSet<string>(purchasedLevels.Keys);
        var upgradesByName = new Dictionary<string, Upgrade>();
        if (availableUpgrades != null)
            foreach (Upgrade upgrade in availableUpgrades)
                if (upgrade != null) upgradesByName[upgrade.UpgradeName] = upgrade;
        // Include saved upgrades outside the menu, without refunding duplicates.
        foreach (Upgrade upgrade in Resources.LoadAll<Upgrade>("Upgrades"))
            if (upgrade != null && !upgradesByName.ContainsKey(upgrade.UpgradeName))
                upgradesByName.Add(upgrade.UpgradeName, upgrade);

        int refund = 0;
        foreach (var entry in upgradesByName)
        {
            string name = entry.Key;
            Upgrade upgrade = entry.Value;
            names.Add(name);
            int level = purchasedLevels.TryGetValue(name, out int purchasedLevel)
                ? purchasedLevel : PlayerPrefs.GetInt("Upgrade_" + name, 0);
            level = Mathf.Clamp(level, 0, upgrade.MaxLevel);
            for (int i = 0; i < level; i++)
                refund += upgrade.GemCostForNextLevel(i);
        }

        foreach (string name in names)
            PlayerPrefs.DeleteKey("Upgrade_" + name);
        purchasedLevels.Clear();
        gems += refund;
        Save();
    }

    // ── Persistence ───────────────────────────────────────────────────────────

    private void Save()
    {
        PlayerPrefs.SetInt("Gems", gems);
        foreach (var kvp in purchasedLevels)
            PlayerPrefs.SetInt("Upgrade_" + kvp.Key, kvp.Value);
        PlayerPrefs.Save();
    }

    private void Load()
    {
        gems = Mathf.Max(0, PlayerPrefs.GetInt("Gems", gems));
        purchasedLevels.Clear();
        if (availableUpgrades == null) return;
        foreach (Upgrade upgrade in availableUpgrades)
        {
            if (upgrade == null) continue;
            int level = Mathf.Clamp(PlayerPrefs.GetInt("Upgrade_" + upgrade.UpgradeName, 0), 0, upgrade.MaxLevel);
            if (level > 0)
                purchasedLevels[upgrade.UpgradeName] = level;
        }
    }
}
