using UnityEngine;

[CreateAssetMenu(fileName = "ConstantTrainingEffect", menuName = "Special Effects/Constant Training Effect")]
public class ConstantTrainingEffect : SpecialEffect
{
    // every attack increases damage by x%
    public float dmgIncreasePerAttack = 0.05f;
    [SerializeField] private int attackCount;
    public override void ModifyOutgoingDamage(DamageContext context)
    {
        attackCount++;
        context.Amount = Mathf.RoundToInt(context.Amount * (1 + dmgIncreasePerAttack * attackCount));
    }
    public override void ResetRuntimeState() => attackCount = 0;
}
