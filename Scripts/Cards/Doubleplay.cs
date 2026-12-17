using UnityEngine;

[CreateAssetMenu(fileName = "Doubleplay", menuName = "Cards/Doubleplay")]
public class Doubleplay : Card
{
    private const int MaxSelfActivations = 5;
    private static int activeCalls;
    private static int selfActivations;

    // All nested Doubleplays share one budget, including branches and different
    // instances. A fresh, independent activation receives a new budget.
    public override void PlayCard(Enemy enemy, Player player, int cardIndex, float multiplier = 1f)
    {
        if (activeCalls == 0) selfActivations = 0;
        activeCalls++;
        try
        {
            int secondaryRoll = DiceManager.Instance.RollSecondaryDie();
            Card selected = BattleCardManager.Instance.GetCard(secondaryRoll);
            for (int i = 0; i < Int1 && enemy.IsAlive && player.IsAlive; i++)
            {
                if (selected is Doubleplay)
                {
                    if (selfActivations >= MaxSelfActivations) break;
                    selfActivations++;
                }
                BattleCardManager.Instance.PlayCard(secondaryRoll, enemy, player);
            }
        }
        finally
        {
            activeCalls--;
            if (activeCalls == 0) selfActivations = 0;
        }
    }
}
