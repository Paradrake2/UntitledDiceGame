using System.Collections;
using UnityEngine;
using System;
using UnityEngine.SceneManagement;

public enum BattlePhase
{
    Shop, PlayerStart, AwaitDice, PlayerTrait, PlayerCards, PlayerEnd,
    EnemyStart, EnemyPhysical, EnemyMagic, EnemyHeal, EnemyShield,
    EnemyEndTrait, EnemyAfterTurns, EnemyEndStatus, EnemyGrowth
}

public class CombatManager : MonoBehaviour
{
    public static CombatManager Instance { get; private set; }

    [SerializeField] private Enemy currentEnemy;
    [SerializeField] private EnemyUI enemyUI;
    [SerializeField] private int currentStage = 1;
    [SerializeField] private Player player;
    [SerializeField] private PlayerUI playerUI;
    [SerializeField] private DiceManager diceManager;
    [SerializeField] private BattleCardManager cardManager;
    [SerializeField] private CardManagerUI cardManagerUI;
    [SerializeField] private EnemyStatusEffectUI enemyStatusEffectUI;

    private int turnNumber;
    private bool battleActive;
    private int enemiesDefeated;
    private bool runStarted;
    private bool runEnded;
    private bool battleEnded;
    private bool showBattleIntro;
    private BattlePhase phase = BattlePhase.Shop;
    private int nextActionIndex;
    private Coroutine battleRoutine;
    [SerializeField] private int gemsPerEnemy = 5;

    public int EnemiesDefeated => enemiesDefeated;
    public bool HasRunEnded => runEnded;
    public bool IsInShop => !battleActive;
    public BattlePhase Phase => phase;
    public int NextActionIndex => nextActionIndex;
    public bool CanInteractWithDice => battleActive && phase == BattlePhase.AwaitDice;

    public event Action<int> PlayerDamageTaken;
    public event Action<int> PlayerHealingReceived;
    public event Action<int> EnemyDamageTaken;
    public event Action<int> EnemyHealingReceived;
    public event Action<int> PlayerShieldGained;
    public event Action<int> EnemyShieldGained;
    public event Action<int> NewTurnStarted;
    public event Action<StatusEffect, bool> StatusEffectApplied; // called when someone gains a status effect. True is player, false is enemy
    public event Action<StatusEffect, bool> StatusEffectRemoved; // called when someone loses a status effect. True is player, false is enemy
    public event Action<StatusEffect, bool> StatusEffectTriggered; // called when a status effect is triggered. True is player, false is enemy
    public event Action<Enemy> EnemySelected;
    public event Action BattleStarted;
    public event Action BattleEnded;
    public event Action BattleWon;               // fires only on player victory
    public event Action RunEnded;                // fires when the player has no revives left
    public event Action PlayerTurnEnded;         // fires at the end of the player's turn
    public event Action<int>      PlayerCoinsGained;
    public event Action<int>      StageIncreased;
    public event Action<int, bool> EnemyDamageDealt; // (amount, isMagic) — player dealing damage to enemy

    // UI events for damage/healing/shield changes. These are separate from the actual damage/healing methods to allow for UI animations to play without affecting the underlying game logic.
    public event Action<int> PlayerHealthDamageTaken; // for UI purposes
    public event Action<int> PlayerHealthHealed; // for UI purposes
    public event Action<int> PlayerShieldDamageTaken; // for UI purposes
    public event Action<int> PlayerShieldHealed; // for UI purposes
    public event Action<int> EnemyHealthDamageTaken; // for UI purposes
    public event Action<int> EnemyHealthHealed; // for UI purposes
    public event Action<int> EnemyShieldDamageTaken; // for UI purposes
    public event Action<int> EnemyShieldHealed; // for UI purposes
    public event Action<int> PlayerCoinsChanged; // for UI purposes
    public event Action EnemyPhysicalAttack;
    public event Action EnemyMagicalAttack;
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }
    public void StartBattle(int stage)
    {
        if (runEnded) return;
        runStarted = true;
        currentStage = stage;
        currentEnemy = DetermineEnemy();
        currentEnemy.ModifyStats(currentStage);
        currentEnemy.InitForBattle();
        player.InitForBattle();
        playerUI.UpdateTexts();

        turnNumber = 0;
        EnemySelected?.Invoke(currentEnemy);
        battleActive = true;
        battleEnded = false;
        phase = BattlePhase.PlayerStart;
        nextActionIndex = 0;
        showBattleIntro = true;

        enemyUI.SetEnemy(currentEnemy);
        var context = new SpecialEffectContext(currentEnemy, player, turnNumber, damageAttempted: 0, damageTaken: 0, isMagic: false);
        currentEnemy.TriggerSpecialEffect(SpecialEffectTrigger.StartOfBattle, context);
        
        
        BattleStarted?.Invoke();
        if (battleRoutine != null) StopCoroutine(battleRoutine);
        battleRoutine = StartCoroutine(BattleLoop());
    }

    /// <summary>Called by ShopManager after the shop closes to advance to the next stage.</summary>
    public void StartNextBattle()
    {
        IncreaseStage();
        StartBattle(currentStage);
    }

    private IEnumerator BattleLoop()
    {
        cardManagerUI?.RefreshUI();
        var animations = AnimationManager.TryGetInstance();
        if (showBattleIntro && currentEnemy.SpecialEffect != null && animations != null)
        {
            showBattleIntro = false;
            bool animationFinished = false;
            void OnSpecialEffectAnimationCompleted()
            {
                animationFinished = true;
                animations.SpecialEffectAnimationCompleted -= OnSpecialEffectAnimationCompleted;
            }

            animations.SpecialEffectAnimationCompleted += OnSpecialEffectAnimationCompleted;
            animations.InvokeSpecialEffectAnimationStarted(true);
            yield return new WaitUntil(() => animationFinished);
        }
        while (battleActive)
        {
            if (Time.timeScale <= 0f)
            {
                yield return null;
                continue;
            }
            if (!player.IsAlive)
            {
                OnPlayerLost();
                continue;
            }
            if (!currentEnemy.IsAlive)
            {
                OnPlayerWon();
                continue;
            }
            // Each step commits its next phase/cursor before yielding. Saves
            // taken while paused therefore never replay a completed action.
            object delay = AdvanceCombat();
            if (battleActive) yield return delay;
        }
    }

    private object AdvanceCombat()
    {
        var playerContext = new StatusEffectContext(player, currentEnemy, true);
        var enemyContext = new StatusEffectContext(player, currentEnemy, false);
        var traitContext = new SpecialEffectContext(currentEnemy, player, turnNumber, 0, 0, false);
        switch (phase)
        {
            case BattlePhase.PlayerStart:
                phase = BattlePhase.AwaitDice;
                nextActionIndex = 0;
                NewTurnStarted?.Invoke(turnNumber);
                if (player.StatusEffects.ConsumeSkipTurn(playerContext)) { phase = BattlePhase.EnemyStart; break; }
                player.StatusEffects.TriggerEffects(StatusEffectTrigger.StartOfTurn, playerContext);
                if (!player.IsAlive) break;
                player.RegenerateHealth();
                player.RegenerateShield();
                diceManager.ResetTurnRollState();
                break;
            case BattlePhase.AwaitDice:
                if (diceManager.DiceFinalized) phase = BattlePhase.PlayerTrait;
                break;
            case BattlePhase.PlayerTrait:
                phase = BattlePhase.PlayerCards;
                currentEnemy.TriggerSpecialEffect(SpecialEffectTrigger.PlayerTurn, traitContext);
                break;
            case BattlePhase.PlayerCards:
                int[] values = diceManager.GetValues();
                if (nextActionIndex >= values.Length) { phase = BattlePhase.PlayerEnd; break; }
                int value = values[nextActionIndex++];
                cardManager.PlayCard(value, currentEnemy, player, diceManager.GetMultiplierForValue(value));
                enemyUI.UpdateTexts();
                return new WaitForSeconds(1f);
            case BattlePhase.PlayerEnd:
                phase = BattlePhase.EnemyStart;
                player.StatusEffects.RemoveEffectsThatExpireAtTurnEnd(true);
                player.StatusEffects.TriggerEffects(StatusEffectTrigger.EndOfTurn, playerContext);
                PlayerTurnEnded?.Invoke();
                break;
            case BattlePhase.EnemyStart:
                phase = BattlePhase.EnemyPhysical;
                nextActionIndex = 0;
                turnNumber++;
                traitContext.turnNumber = turnNumber;
                diceManager.diceManagerUI?.ClearDiceUI();
                if (currentEnemy.StatusEffects.ConsumeSkipTurn(enemyContext)) { phase = BattlePhase.PlayerStart; break; }
                currentEnemy.StatusEffects.TriggerEffects(StatusEffectTrigger.StartOfTurn, enemyContext);
                if (currentEnemy.IsAlive) currentEnemy.TriggerSpecialEffect(SpecialEffectTrigger.StartOfTurn, traitContext);
                break;
            case BattlePhase.EnemyPhysical:
                if (nextActionIndex >= currentEnemy.EnemyStats.physicalAttackAmount)
                { phase = BattlePhase.EnemyMagic; nextActionIndex = 0; break; }
                ExecuteEnemyAttack(false, nextActionIndex++);
                return new WaitForSeconds(1f);
            case BattlePhase.EnemyMagic:
                if (nextActionIndex >= currentEnemy.EnemyStats.magicalAttackAmount)
                { phase = BattlePhase.EnemyHeal; nextActionIndex = 0; break; }
                ExecuteEnemyAttack(true, nextActionIndex++);
                return new WaitForSeconds(1f);
            case BattlePhase.EnemyHeal:
                phase = BattlePhase.EnemyShield;
                currentEnemy.Heal(currentEnemy.EnemyStats.healAmount);
                break;
            case BattlePhase.EnemyShield:
                phase = BattlePhase.EnemyEndTrait;
                currentEnemy.AddShield(currentEnemy.EnemyStats.shieldAmount);
                break;
            case BattlePhase.EnemyEndTrait:
                phase = BattlePhase.EnemyAfterTurns;
                currentEnemy.TriggerSpecialEffect(SpecialEffectTrigger.EndOfTurn, traitContext);
                break;
            case BattlePhase.EnemyAfterTurns:
                phase = BattlePhase.EnemyEndStatus;
                currentEnemy.TriggerSpecialEffect(SpecialEffectTrigger.AfterNTurns, traitContext);
                break;
            case BattlePhase.EnemyEndStatus:
                phase = BattlePhase.EnemyGrowth;
                currentEnemy.StatusEffects.RemoveEffectsThatExpireAtTurnEnd(false);
                currentEnemy.StatusEffects.TriggerEffects(StatusEffectTrigger.EndOfTurn, enemyContext);
                break;
            case BattlePhase.EnemyGrowth:
                phase = BattlePhase.PlayerStart;
                currentEnemy.IncreaseTurnStats(currentStage);
                break;
        }
        playerUI.UpdateTexts();
        enemyUI.UpdateTexts();
        return null;
    }

    private void ExecuteEnemyAttack(bool isMagic, int index)
    {
        if (isMagic) EnemyMagicalAttack?.Invoke(); else EnemyPhysicalAttack?.Invoke();
        int damage = isMagic ? currentEnemy.EnemyStats.magicalAttackDamage : currentEnemy.EnemyStats.physicalAttackDamage;
        var context = new DamageContext(damage, isMagic, currentEnemy.CurrentShield > 0, currentEnemy, player, index);
        currentEnemy.TriggerSpecialEffect(SpecialEffectTrigger.DealingDamage, null, context);
        context.Amount = currentEnemy.StatusEffects.ModifyOutgoingDamage(context.Amount, isMagic,
            new StatusEffectContext(player, currentEnemy, false));
        int taken = player.TakeDamage(context.Amount, isMagic);
        var traitContext = new SpecialEffectContext(currentEnemy, player, turnNumber, context.Amount, taken, isMagic);
        currentEnemy.TriggerSpecialEffect(SpecialEffectTrigger.OnDamageDealt, traitContext);
        if (isMagic) enemyUI.FlashMagicalDamageText(); else enemyUI.FlashPhysicalDamageText();
        playerUI.UpdateTexts();
        enemyUI.UpdateTexts();
    }
    private void OnPlayerWon()
    {
        if (battleEnded || runEnded) return;
        enemiesDefeated++;
        battleActive = false;
        phase = BattlePhase.Shop;
        player.AddCoins(currentEnemy.CoinReward);
        BattleWon?.Invoke();
        EndBattle();
    }

    private void OnPlayerLost()
    {
        if (runEnded) return;
        if (player.TryRevive())
        {
            // Player had a revive charge — restore health and continue the run.
            playerUI.UpdateTexts();
            battleActive = true;
            phase = BattlePhase.PlayerStart;
            nextActionIndex = 0;
            return;
        }

        // Pay once for the whole run, then invalidate the completed run's save.
        runEnded = true;
        battleActive = false;
        battleEnded = true;
        phase = BattlePhase.Shop;
        int gemsEarned = enemiesDefeated * gemsPerEnemy;
        if (UpgradeManager.Instance != null)
            UpgradeManager.Instance.AddGems(gemsEarned);

        InProgressGame.ClearSave();
        RunEnded?.Invoke();
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void EndBattle()
    {
        if (battleEnded) return;
        battleEnded = true;
        battleActive = false;
        phase = BattlePhase.Shop;
        var ctx = new SpecialEffectContext(currentEnemy, player, turnNumber, damageAttempted: 0, damageTaken: 0, isMagic: false);
        currentEnemy.TriggerSpecialEffect(SpecialEffectTrigger.EndOfBattle, ctx);
        diceManager.diceManagerUI.ClearDiceUI();
        BattleEnded?.Invoke();
        ShopManager.Instance.OpenShop();
    }

    public void CompleteSpecialEncounter()
    {
        if (battleActive) OnPlayerWon();
    }

    public void RestoreCombatState(BattlePhase savedPhase, int savedIndex)
    {
        phase = Enum.IsDefined(typeof(BattlePhase), savedPhase) ? savedPhase : BattlePhase.PlayerStart;
        nextActionIndex = Mathf.Max(0, savedIndex);
        showBattleIntro = false;
    }

    public void IncreaseStage()
    {
        currentStage++;
        StageIncreased?.Invoke(currentStage);
    }

    public void ResetStage()
    {
        currentStage = 1;
    }

    public Enemy DetermineEnemy()
    {
        // Choose which enemy to spawn from a pool based on current stage
        currentEnemy = EnemySelector.Instance.DetermineEnemy(currentStage);
        return currentEnemy;
    }
    private IEnumerator Start()
    {
        // Let card managers finish creating their runtime cards before restoring
        // saved slots or presenting the initial loadout.
        yield return null;
        player.InitForRun();
        InProgressGame savedGame = InProgressGame.LoadFromPlayerPrefs();
        runStarted = true;
        if (savedGame != null)
        {
            savedGame.LoadGame();
            if (!savedGame.IsShopSave)
            {
                ResumeBattleFromSave();
                yield break;
            }
        }
        else
        {
            currentStage = 0;
            enemiesDefeated = 0;
            AchievementManager.Instance?.BeginRun();
        }

        AchievementManager.Instance?.GrantUnlockedRewards();
        ShopManager.Instance.OpenShop();
    }

    public void SetEnemiesDefeated(int count)
    {
        enemiesDefeated = Mathf.Max(0, count);
    }

    public void SaveProgress()
    {
        if (runStarted && !runEnded)
            InProgressGame.CreateFromCurrentState().SaveToPlayerPrefs();
    }

    private void OnApplicationQuit()
    {
        SaveProgress();
    }

    public void ResumeBattleFromSave()
    {
        if (runEnded) return;
        runStarted = true;
        if (currentEnemy == null)
        {
            currentEnemy = DetermineEnemy();
            if (currentEnemy != null)
            {
                currentEnemy.ModifyStats(currentStage);
                currentEnemy.InitForBattle();
            }
        }

        battleActive = true;
        battleEnded = false;
        // Hiding the shop during a restored battle must not advance the stage.
        ShopManager.OnShopOpened?.Invoke(false);
        EnemySelected?.Invoke(currentEnemy);
        enemyUI?.SetEnemy(currentEnemy);
        playerUI?.UpdateTexts();
        cardManagerUI?.RefreshUI();
        NotifyPlayerStatusEffectApplied(null);
        NotifyEnemyStatusEffectApplied(null);
        diceManager.RefreshDisplay(phase == BattlePhase.AwaitDice || phase == BattlePhase.PlayerTrait || phase == BattlePhase.PlayerCards);
        if (battleRoutine != null) StopCoroutine(battleRoutine);
        battleRoutine = StartCoroutine(BattleLoop());
    }
    public void NotifyPlayerStatusEffectRemoved(StatusEffect effect)
    {
        StatusEffectRemoved?.Invoke(effect, true);
    }
    public void NotifyEnemyStatusEffectRemoved(StatusEffect effect)
    {
        StatusEffectRemoved?.Invoke(effect, false);
    }
    public void NotifyPlayerStatusEffectApplied(StatusEffect effect)
    {
        StatusEffectApplied?.Invoke(effect, true);
    }
    public void NotifyEnemyStatusEffectApplied(StatusEffect effect)
    {
        StatusEffectApplied?.Invoke(effect, false);
    }
    public void NotifyStatusEffectTriggered(StatusEffect effect, bool isPlayer)
    {
        Debug.Log($"Status effect triggered: {effect.name}, isPlayer: {isPlayer}");
        StatusEffectTriggered?.Invoke(effect, isPlayer);
    }

    public void NotifyEnemyDamageDealt(int amount, bool isMagic)
    {
        EnemyDamageDealt?.Invoke(amount, isMagic);
        Debug.Log($"[CombatManager] Enemy damage dealt: {amount} (Magic: {isMagic})");
    }

    public void NotifyPlayerShieldGained(int amount)
        => PlayerShieldGained?.Invoke(amount);

    public void NotifyPlayerDamageTaken(int amount)
        => PlayerDamageTaken?.Invoke(amount);

    public void NotifyPlayerHealingReceived(int amount)
        => PlayerHealingReceived?.Invoke(amount);

    public void NotifyPlayerCoinsGained(int amount)
        => PlayerCoinsGained?.Invoke(amount);

    
    // UI functions for damage/healing/shield changes. These are separate from the actual damage/healing methods to allow for UI animations to play without affecting the underlying game logic.
    public void NotifyPlayerHealthDamageTakenUI(int amount)
        => PlayerHealthDamageTaken?.Invoke(amount);
    public void NotifyPlayerHealthHealedUI(int amount)
        => PlayerHealthHealed?.Invoke(amount);
    public void NotifyPlayerShieldDamageTakenUI(int amount)
        => PlayerShieldDamageTaken?.Invoke(amount);
    public void NotifyPlayerShieldHealedUI(int amount)
        => PlayerShieldHealed?.Invoke(amount);
    public void NotifyEnemyHealthDamageTakenUI(int amount)
        => EnemyHealthDamageTaken?.Invoke(amount);
    public void NotifyEnemyHealthHealedUI(int amount)
        => EnemyHealthHealed?.Invoke(amount);
    public void NotifyEnemyShieldDamageTakenUI(int amount)
        => EnemyShieldDamageTaken?.Invoke(amount);
    public void NotifyEnemyShieldHealedUI(int amount)
        => EnemyShieldHealed?.Invoke(amount);
    public void NotifyPlayerCoinsChangedUI(int amount)
        => PlayerCoinsChanged?.Invoke(amount);
    public int GetCurrentStage() => currentStage;
    public int GetTurnNumber() => turnNumber;
    public Enemy GetCurrentEnemy() => currentEnemy;
    public void SetCurrentEnemy(Enemy enemy)
    {
        currentEnemy = enemy;
        enemyUI?.SetEnemy(currentEnemy);
    }
    public void SetTurnNumber(int turn)
    {
        turnNumber = turn;
    }
    public void SetCurrentStage(int stage)
    {
        currentStage = stage;
    }
}
