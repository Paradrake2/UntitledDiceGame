using UnityEngine;

[CreateAssetMenu(fileName = "HeavyHitterEffect", menuName = "Special Effects/Heavy Hitter Effect")]
public class HeavyHitterEffect : SpecialEffect
{
    // every x attacks deal y% more damage
    public int attackThreshold = 3; // ex: every 3 attacks
    public float damageIncreasePercentage = 0.5f; // 50% damage increase
    [SerializeField] private int attackCount;

    public override void ModifyOutgoingDamage(DamageContext context)
    {
        attackCount++;
        if (attackCount % Mathf.Max(1, attackThreshold) == 0)
        {
            context.Amount = Mathf.RoundToInt(context.Amount * (1 + damageIncreasePercentage));
        }
    }
    public override void ResetRuntimeState() => attackCount = 0;
}
