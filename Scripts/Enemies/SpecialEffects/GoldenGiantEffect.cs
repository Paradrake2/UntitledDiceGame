using UnityEngine;

[CreateAssetMenu(fileName = "GoldenGiantEffect", menuName = "Special Effects/Golden Giant Effect")]
public class GoldenGiantEffect : SpecialEffect
{
    // end battle after x turns, grant coins equival to how much damage the player dealt
    public int turnLimit = 10; // end battle after 10 turns
    [SerializeField] private bool rewardGranted;

    public override bool ShouldTrigger(SpecialEffectTrigger checkTrigger, int turnNumber, bool bypassTurnThreshold = false)
        => checkTrigger == SpecialEffectTrigger.EndOfBattle ||
           (checkTrigger == SpecialEffectTrigger.AfterNTurns && turnNumber >= turnLimit);

    public override void ApplyEffect(SpecialEffectContext context)
    {
        if (!CombatManager.Instance.IsInShop && context.turnNumber >= turnLimit)
        {
            CombatManager.Instance.CompleteSpecialEncounter();
            return;
        }
        if (!CombatManager.Instance.IsInShop || rewardGranted) return;
        rewardGranted = true;
        int totalDamageDealt = context.enemy.GetMaxHealth() - context.enemy.CurrentHealth;
        float percentageOfMaxHealth = Mathf.Clamp01((float)totalDamageDealt / Mathf.Max(1, context.enemy.GetMaxHealth()));
        int coinsToGrant = Mathf.RoundToInt(percentageOfMaxHealth * 100); // 100 coins is maximum reward
        if (coinsToGrant > 0) context.player.AddCointsFlat(coinsToGrant);
    }
    public override void ResetRuntimeState() => rewardGranted = false;
}
