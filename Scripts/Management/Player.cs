using UnityEngine;

public class Player : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private BattleCardManager cardManager;
    [SerializeField] private PlayerUI playerUI;

    [SerializeField] private int currentHealth;
    [SerializeField] private int currentShield;
    [SerializeField] private int coins;
    private StatusEffectHandler statusEffects = new StatusEffectHandler();

    // Upgrade-driven stats — refreshed at the start of each battle via InitForBattle().
    private int outgoingDamageBonus;
    private int damageReduction;
    private int coinBonus;
    private int revivesRemaining;
    private float healthRegen;
    private int shieldRegen;
    private bool runInitialized;

    public StatusEffectHandler StatusEffects => statusEffects;
    public int OutgoingDamageBonus => outgoingDamageBonus;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public int CurrentShield => currentShield;
    public int Coins => coins;
    public int RevivesRemaining => revivesRemaining;
    public bool IsAlive => currentHealth > 0;
    public BattleCardManager CardManager => cardManager;

    private void Awake()
    {
        currentHealth = maxHealth;
        currentShield = 0;
    }

    // Run bonuses are granted once. Loading a save then restores the saved
    // coin balance and remaining revive charges over these initial values.
    public void InitForRun()
    {
        if (runInitialized) return;
        runInitialized = true;

        if (UpgradeManager.Instance != null)
        {
            maxHealth += UpgradeManager.Instance.GetTotalInt(UpgradeType.HealthBonus);
            coins += UpgradeManager.Instance.GetTotalInt(UpgradeType.StartingCoins);
            revivesRemaining = UpgradeManager.Instance.GetTotalInt(UpgradeType.Revive);
        }

        RefreshUpgradeStats();
        currentHealth = maxHealth;
        currentShield = 0;
        playerUI?.UpdateTexts();
    }

    public void InitForBattle()
    {
        InitForRun();
        RefreshUpgradeStats();
        currentHealth = maxHealth;
        currentShield = 0;
        statusEffects.Clear();
    }

    private void RefreshUpgradeStats()
    {
        if (UpgradeManager.Instance != null)
        {
            outgoingDamageBonus = UpgradeManager.Instance.GetTotalInt(UpgradeType.OutgoingDamageBonus); // this should be applied in DamageManager when calculating damage, not here. Temporary changes and all that
            damageReduction     = UpgradeManager.Instance.GetTotalInt(UpgradeType.DamageReduction);
            coinBonus           = UpgradeManager.Instance.GetTotalInt(UpgradeType.CoinBonus);
            healthRegen         = UpgradeManager.Instance.GetTotalFloat(UpgradeType.HealthRegen);
            shieldRegen         = UpgradeManager.Instance.GetTotalInt(UpgradeType.ShieldRegen);
        }
    }

    // Physical damage hits shield first; magic damage bypasses shield entirely.
    // Damage reduction from upgrades is applied before shield calculations.
    public int TakeDamage(int amount, bool isMagic, bool dealDamage = true)
    {
        var context = new StatusEffectContext(this, CombatManager.Instance?.GetCurrentEnemy(), isPlayerEffect: true);
        amount = statusEffects.ModifyIncomingDamage(amount, isMagic, context, consume: dealDamage);
        int reduced = Mathf.Max(0, amount - damageReduction);
        if (!dealDamage) return reduced;
        int healthBefore = currentHealth;
        int shieldBefore = currentShield;
        Debug.Log("Damage:" + reduced);
        if (dealDamage)
        {
            if (isMagic)
            {
                currentHealth = Mathf.Max(0, currentHealth - reduced);
                // call player health damage taken
                CombatManager.Instance?.NotifyPlayerHealthDamageTakenUI(reduced); // for UI animation
            }
            else
            {
                int shieldAbsorbed = Mathf.Min(currentShield, reduced);
                currentShield -= shieldAbsorbed;
                if (shieldAbsorbed > 0)
                {
                    CombatManager.Instance?.NotifyPlayerShieldDamageTakenUI(shieldAbsorbed); // for UI animation
                }
                int remaining = reduced - shieldAbsorbed;
                if (remaining >0 ) CombatManager.Instance?.NotifyPlayerHealthDamageTakenUI(remaining); // for UI animation
                currentHealth = Mathf.Max(0, currentHealth - remaining);
            }
        }
        playerUI?.UpdateTexts();
        int damageTaken = healthBefore - currentHealth + shieldBefore - currentShield;
        if (damageTaken > 0) CombatManager.Instance?.NotifyPlayerDamageTaken(damageTaken);
        return reduced;
    }
    public void Heal(int amount)
    {
        if (statusEffects.HasStatusEffectOfType<RecoveryBlockEffect>()) // if has recovery block effect, prevent healing
        {
            return;
        }
        int healed = Mathf.Min(Mathf.Max(0, amount), maxHealth - currentHealth);
        currentHealth += healed;
        Debug.Log($"Player healed for {healed}. Current health: {currentHealth}/{maxHealth}");
        if (playerUI != null) playerUI.UpdateTexts();
        if (healed > 0)
        {
            CombatManager.Instance?.NotifyPlayerHealingReceived(healed);
            CombatManager.Instance?.NotifyPlayerHealthHealedUI(healed);
        }
    }

    public void AddShield(int amount)
    {
        currentShield += amount;
        if (playerUI != null) playerUI.UpdateTexts();
        CombatManager.Instance?.NotifyPlayerShieldGained(amount); // for logic
        if (amount > 0) CombatManager.Instance?.NotifyPlayerShieldHealedUI(amount); // for UI animation
    }
    // for instances where coin gain is affected by coin bonus
    public void AddCoins(int amount)
    {
        int total = amount + coinBonus;
        coins += total;
        playerUI.UpdateTexts();
        CombatManager.Instance?.NotifyPlayerCoinsGained(total);
        CombatManager.Instance?.NotifyPlayerCoinsChangedUI(coins); // for UI animation
    }
    // for instances where coin gain is not affected by coin bonus
    public void AddCointsFlat(int amount)
    {
        coins += amount;
        playerUI.UpdateTexts();
        CombatManager.Instance?.NotifyPlayerCoinsGained(amount);
        CombatManager.Instance?.NotifyPlayerCoinsChangedUI(coins); // for UI animation
    }

    // Consumes one revive charge, restoring the player to full health.
    // Returns true if a revive was available.

    public bool TryRevive()
    {
        if (revivesRemaining <= 0) return false;
        revivesRemaining--;
        currentHealth = maxHealth;
        currentShield = 0;
        statusEffects.Clear();
        return true;
    }
    public void SpendCoins(int amount)
    {
        if (amount > coins)
        {
            Debug.LogError($"Attempted to spend {amount} coins, but only {coins} available.");
            return;
        }
        coins -= amount;
        playerUI.UpdateTexts();
        CombatManager.Instance?.NotifyPlayerCoinsChangedUI(coins); // for UI animation
    }
    
    // called exclusively at the start of a turn, all other healing goes through the Heal function instead
    public void RegenerateHealth()
    {
        if (healthRegen > 0)
        {
            int heal = Mathf.CeilToInt(healthRegen * maxHealth);
            Debug.Log($"Player regenerates {heal} health at the start of the turn.");
            Heal(heal);
        }
    }

    public void RegenerateShield()
    {
        if (shieldRegen > 0) AddShield(shieldRegen);
    }
    public void SetCoins(int amount)
    {
        coins = amount;
        playerUI?.UpdateTexts();
        CombatManager.Instance?.NotifyPlayerCoinsChangedUI(coins); // for UI animation
    }
    public void SetCurrentHealth(int amount)
    {
        currentHealth = Mathf.Clamp(amount, 0, maxHealth);
        playerUI?.UpdateTexts();
    }
    public void SetCurrentShield(int amount)
    {
        currentShield = Mathf.Max(0, amount);
        playerUI?.UpdateTexts();
    }

    public void SetRevivesRemaining(int amount)
    {
        revivesRemaining = Mathf.Max(0, amount);
        playerUI?.UpdateTexts();
    }

    public PlayerRunStats CaptureRunStats() => new PlayerRunStats
    {
        maxHealth = maxHealth, outgoingDamageBonus = outgoingDamageBonus,
        damageReduction = damageReduction, coinBonus = coinBonus,
        healthRegen = healthRegen, shieldRegen = shieldRegen
    };

    public void RestoreRunStats(PlayerRunStats saved)
    {
        if (saved == null) return;
        maxHealth = Mathf.Max(1, saved.maxHealth);
        outgoingDamageBonus = saved.outgoingDamageBonus;
        damageReduction = saved.damageReduction;
        coinBonus = saved.coinBonus;
        healthRegen = saved.healthRegen;
        shieldRegen = saved.shieldRegen;
    }
}

[System.Serializable]
public class PlayerRunStats
{
    public int maxHealth;
    public int outgoingDamageBonus;
    public int damageReduction;
    public int coinBonus;
    public float healthRegen;
    public int shieldRegen;
}
