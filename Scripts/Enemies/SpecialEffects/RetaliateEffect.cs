using UnityEngine;

[CreateAssetMenu(fileName = "RetaliateEffect", menuName = "Special Effects/Retaliate Effect")]
public class RetaliateEffect : SpecialEffect
{
    // whenever the shield takes damage, retaliate with x% of the damage to the shield
    public float retaliatePercentage = 0.5f; // Retaliate with 50% of the damage taken
    public override void ModifyIncomingDamage(DamageContext context)
    {
        if (context == null || context.IsMagic || context.Enemy == null || context.Player == null) return;
        int shieldAbsorbed = Mathf.Min(context.Enemy.CurrentShield, Mathf.Max(0, context.Amount));
        int retaliateDamage = Mathf.RoundToInt(shieldAbsorbed * retaliatePercentage);
        if (retaliateDamage > 0) context.Player.TakeDamage(retaliateDamage, false);
    }
}
