using System;
using UnityEngine;

// Stores the data for a game that is currently in progress so it can be saved and loaded later.
[System.Serializable]
public class InProgressGame
{
    private const string SaveKey = "InProgressGame";

    public int currentCoins;
    public int currentStage;
    public string[] ownedCardNames;
    public string index1;
    public string index2;
    public string index3;
    public string index4;
    public string index5;
    public string index6;
    public string currentEnemyName;
    public int currentTurn;
    public int currentEnemyHealth;
    public int currentEnemyShield;
    public int currentPlayerHealth;
    public int currentPlayerShield;
    public int currentRevivesRemaining;
    public int saveVersion;
    public int enemiesDefeated;
    public bool inShop;
    public int[] ownedCardLevels;
    public BattlePhase combatPhase;
    public int nextActionIndex;
    public DiceSaveData dice;
    public StatusEffectSaveData[] playerStatuses;
    public StatusEffectSaveData[] enemyStatuses;
    public EnemyStats enemyStats;
    public string enemyTraitState;
    public string randomState;
    public string achievementState;
    public PlayerRunStats playerStats;

    // Older saves did not distinguish shops from battles.
    public bool IsShopSave => saveVersion > 0 ? inShop : currentEnemyHealth <= 0;

    public InProgressGame(int currentCoins, int currentStage, string[] ownedCardNames, string index1, string index2, string index3, string index4, string index5, string index6, string currentEnemyName, int currentTurn, int currentEnemyHealth, int currentEnemyShield, int currentPlayerHealth, int currentPlayerShield, int currentRevivesRemaining)
    {
        this.currentCoins = currentCoins;
        this.currentStage = currentStage;
        this.ownedCardNames = ownedCardNames;
        this.index1 = index1;
        this.index2 = index2;
        this.index3 = index3;
        this.index4 = index4;
        this.index5 = index5;
        this.index6 = index6;
        this.currentEnemyName = currentEnemyName;
        this.currentTurn = currentTurn;
        this.currentEnemyHealth = currentEnemyHealth;
        this.currentEnemyShield = currentEnemyShield;
        this.currentPlayerHealth = currentPlayerHealth;
        this.currentPlayerShield = currentPlayerShield;
        this.currentRevivesRemaining = currentRevivesRemaining;
    }

    public static InProgressGame CreateFromCurrentState()
    {
        Player player = GameObject.FindAnyObjectByType<Player>();
        CombatManager combatManager = CombatManager.Instance;
        BattleCardManager battleCardManager = BattleCardManager.Instance;

        int coins = player != null ? player.Coins : 0;
        int stage = combatManager != null ? combatManager.GetCurrentStage() : 1;

        Card[] runCards = battleCardManager != null ? battleCardManager.GetRunCards() : new Card[0];
        string[] ownedCardNames = new string[runCards.Length];
        int[] ownedCardLevels = new int[runCards.Length];
        for (int i = 0; i < runCards.Length; i++)
        {
            ownedCardNames[i] = runCards[i] != null ? runCards[i].name : string.Empty;
            ownedCardLevels[i] = runCards[i] != null ? runCards[i].UpgradeLevel : 0;
        }

        string currentEnemyName = combatManager != null && combatManager.GetCurrentEnemy() != null ? combatManager.GetCurrentEnemy().name : string.Empty;
        int turn = combatManager != null ? combatManager.GetTurnNumber() : 0;
        int enemyHealth = combatManager != null && combatManager.GetCurrentEnemy() != null ? combatManager.GetCurrentEnemy().CurrentHealth : 0;
        int enemyShield = combatManager != null && combatManager.GetCurrentEnemy() != null ? combatManager.GetCurrentEnemy().CurrentShield : 0;
        int playerHealth = player != null ? player.CurrentHealth : 0;
        int playerShield = player != null ? player.CurrentShield : 0;
        int revivesRemaining = player != null ? player.RevivesRemaining : 0;

        return new InProgressGame(
            coins,
            stage,
            ownedCardNames,
            GetCardName(battleCardManager, 1),
            GetCardName(battleCardManager, 2),
            GetCardName(battleCardManager, 3),
            GetCardName(battleCardManager, 4),
            GetCardName(battleCardManager, 5),
            GetCardName(battleCardManager, 6),
            currentEnemyName,
            turn,
            enemyHealth,
            enemyShield,
            playerHealth,
            playerShield,
            revivesRemaining)
        {
            saveVersion = 2,
            enemiesDefeated = combatManager != null ? combatManager.EnemiesDefeated : 0,
            inShop = combatManager == null || combatManager.IsInShop,
            ownedCardLevels = ownedCardLevels,
            combatPhase = combatManager != null ? combatManager.Phase : BattlePhase.Shop,
            nextActionIndex = combatManager != null ? combatManager.NextActionIndex : 0,
            dice = DiceManager.Instance != null ? DiceManager.Instance.CaptureState() : null,
            playerStatuses = player?.StatusEffects.CaptureState(),
            playerStats = player?.CaptureRunStats(),
            enemyStatuses = combatManager?.GetCurrentEnemy()?.StatusEffects.CaptureState(),
            enemyStats = combatManager?.GetCurrentEnemy()?.CaptureStats(),
            enemyTraitState = combatManager?.GetCurrentEnemy()?.SpecialEffect?.CaptureRuntimeState(),
            randomState = JsonUtility.ToJson(UnityEngine.Random.state),
            achievementState = AchievementManager.Instance?.CaptureRuntimeState()
        };
    }

    public void SaveToPlayerPrefs()
    {
        if (CombatManager.Instance != null && CombatManager.Instance.HasRunEnded) return;
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    public static InProgressGame LoadFromPlayerPrefs()
    {
        if (!PlayerPrefs.HasKey(SaveKey))
        {
            return null;
        }

        string json = PlayerPrefs.GetString(SaveKey);
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        return JsonUtility.FromJson<InProgressGame>(json);
    }

    public static bool HasSave()
    {
        return PlayerPrefs.HasKey(SaveKey) && !string.IsNullOrEmpty(PlayerPrefs.GetString(SaveKey));
    }

    public static void ClearSave()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }

    public void LoadGame()
    {
        Player player = GameObject.FindAnyObjectByType<Player>();
        if (player != null)
        {
            player.InitForRun();
            if (saveVersion >= 2) player.RestoreRunStats(playerStats);
            player.SetCoins(currentCoins);
            player.SetCurrentHealth(currentPlayerHealth);
            player.SetCurrentShield(currentPlayerShield);
            player.SetRevivesRemaining(currentRevivesRemaining);
            if (saveVersion >= 2) player.StatusEffects.RestoreState(playerStatuses);
        }

        if (CombatManager.Instance != null)
        {
            CombatManager.Instance.SetCurrentStage(currentStage);
            CombatManager.Instance.SetTurnNumber(currentTurn);
            int defeatedCount = saveVersion > 0 ? enemiesDefeated : Mathf.Max(0, currentStage - (IsShopSave ? 0 : 1));
            CombatManager.Instance.SetEnemiesDefeated(defeatedCount);
            Enemy enemy = IsShopSave ? null : ResolveEnemy(currentEnemyName);
            if (enemy != null)
            {
                enemy.ModifyStats(currentStage);
                enemy.InitForBattle();
                if (saveVersion >= 2)
                {
                    enemy.RestoreStats(enemyStats);
                    enemy.StatusEffects.RestoreState(enemyStatuses);
                    enemy.SpecialEffect?.RestoreRuntimeState(enemyTraitState);
                }
                enemy.SetCurrentHealth(currentEnemyHealth);
                enemy.SetCurrentShield(currentEnemyShield);
            }
            CombatManager.Instance.SetCurrentEnemy(enemy);
            CombatManager.Instance.RestoreCombatState(IsShopSave ? BattlePhase.Shop :
                (saveVersion >= 2 ? combatPhase : BattlePhase.PlayerStart), nextActionIndex);
        }

        if (BattleCardManager.Instance != null)
        {
            BattleCardManager.Instance.runCards = ResolveRunCards(ownedCardNames);
            if (ownedCardLevels != null)
            {
                Card[] cards = BattleCardManager.Instance.runCards;
                for (int i = 0; i < cards.Length && i < ownedCardLevels.Length; i++)
                    cards[i]?.RestoreUpgradeLevel(ownedCardLevels[i]);
            }
            BattleCardManager.Instance.SetCard(1, ResolveCardByName(index1));
            BattleCardManager.Instance.SetCard(2, ResolveCardByName(index2));
            BattleCardManager.Instance.SetCard(3, ResolveCardByName(index3));
            BattleCardManager.Instance.SetCard(4, ResolveCardByName(index4));
            BattleCardManager.Instance.SetCard(5, ResolveCardByName(index5));
            BattleCardManager.Instance.SetCard(6, ResolveCardByName(index6));
        }
        if (saveVersion >= 2)
        {
            DiceManager.Instance?.RestoreState(dice);
            AchievementManager.Instance?.RestoreRuntimeState(achievementState);
            if (!string.IsNullOrEmpty(randomState))
                UnityEngine.Random.state = JsonUtility.FromJson<UnityEngine.Random.State>(randomState);
        }
    }

    private static string GetCardName(BattleCardManager battleCardManager, int position)
    {
        Card card = battleCardManager != null ? battleCardManager.GetCard(position) : null;
        return card != null ? card.name : string.Empty;
    }

    private static Card ResolveCardByName(string cardName)
    {
        if (string.IsNullOrEmpty(cardName))
        {
            return null;
        }

        if (CardManager.Instance != null)
        {
            if (CardManager.Instance.unlockedCards != null)
            {
                foreach (Card card in CardManager.Instance.unlockedCards)
                {
                    if (card != null && card.name == cardName)
                    {
                        return CardManager.Instance.CreateRuntimeCard(card);
                    }
                }
            }

            if (CardManager.Instance.AllCards != null)
            {
                foreach (Card card in CardManager.Instance.AllCards)
                {
                    if (card != null && card.name == cardName)
                    {
                        return CardManager.Instance.CreateRuntimeCard(card);
                    }
                }
            }

            if (CardManager.Instance.defaultCards != null)
            {
                foreach (Card card in CardManager.Instance.defaultCards)
                {
                    if (card != null && card.name == cardName)
                    {
                        return CardManager.Instance.CreateRuntimeCard(card);
                    }
                }
            }
        }

        foreach (Card card in Resources.FindObjectsOfTypeAll<Card>())
        {
            if (card != null && card.name == cardName)
            {
                return card;
            }
        }

        return null;
    }

    private static Card[] ResolveRunCards(string[] cardNames)
    {
        if (cardNames == null || cardNames.Length == 0)
        {
            return new Card[0];
        }

        Card[] resolvedCards = new Card[cardNames.Length];
        for (int i = 0; i < cardNames.Length; i++)
        {
            resolvedCards[i] = ResolveCardByName(cardNames[i]);
        }

        return resolvedCards;
    }

    private static Enemy ResolveEnemy(string enemyName)
    {
        if (string.IsNullOrEmpty(enemyName))
        {
            return null;
        }

        string templateName = enemyName.Replace("(Clone)", string.Empty).Trim();
        foreach (Enemy enemy in Resources.LoadAll<Enemy>("Enemies"))
        {
            if (enemy != null && enemy.name == templateName)
            {
                return UnityEngine.Object.Instantiate(enemy);
            }
        }

        return null;
    }
}
