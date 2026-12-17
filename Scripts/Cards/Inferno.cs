using UnityEngine;

[CreateAssetMenu(fileName = "Inferno", menuName = "Cards/Inferno")]
public class Inferno : Card
{
    [SerializeField] private BurnEffect burnEffect;

    public override void PlayCard(Enemy enemy, Player player, int index, float multiplier = 1f)
    {
        int damage = Mathf.RoundToInt(Damage * multiplier) + player.OutgoingDamageBonus;
        DamageManager.Instance.ApplyDamageToEnemy(enemy, player, damage, true, index);
        if (enemy.IsAlive && burnEffect != null && enemy.InflictDebuff(burnEffect, Mathf.Max(1, Int1)))
            CombatManager.Instance?.NotifyEnemyStatusEffectApplied(burnEffect);
    }
}
