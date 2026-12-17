using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Manages all active status effects on a single combatant (Player or Enemy).
/// Call TriggerEffects at the appropriate points in the turn, and ModifyOutgoingDamage
/// before dealing physical or magic damage.
/// </summary>
public class StatusEffectHandler
{
    private readonly List<StatusEffectInstance> activeEffects = new List<StatusEffectInstance>();

    public IReadOnlyList<StatusEffectInstance> ActiveEffects => activeEffects;

    /// <summary>
    /// Adds a new instance of the given effect to this combatant.
    /// If the effect is not stackable and is already active, extends the duration instead.
    /// </summary>
    public void AddEffect(StatusEffect effect, int duration)
    {
        if (!effect.Stackable && activeEffects.Exists(i => i.Effect.GetType() == effect.GetType()))
        {
            StatusEffectInstance existing = activeEffects.Find(i => i.Effect.GetType() == effect.GetType());
            existing.ExtendDuration();
            return;
        }
        activeEffects.Add(new StatusEffectInstance(effect, duration));
        
        Debug.Log($"Added effect: {effect.name}, duration: {effect.duration}");
    }

    /// <summary>
    /// Fires all active effects whose trigger matches, then expires any that have run out of duration.
    /// Use for StartOfTurn and EndOfTurn triggers.
    /// </summary>
    public void TriggerEffects(StatusEffectTrigger trigger, StatusEffectContext ctx)
    {
        // UI notifications can sort the live list; iterate a stable snapshot.
        var effectsCopy = new List<StatusEffectInstance>(activeEffects);
        for (int i = effectsCopy.Count - 1; i >= 0; i--)
        {
            StatusEffectInstance instance = effectsCopy[i];
            if (instance.Effect.Trigger != trigger || !activeEffects.Contains(instance)) continue;

            instance.Effect.OnTrigger(ctx);
            if (instance.DecrementDuration())
                activeEffects.Remove(instance);
            Debug.Log($"Triggered effect: {instance.Effect.name}, remaining duration: {instance.RemainingDuration}");
            CombatManager.Instance.NotifyStatusEffectTriggered(instance.Effect, ctx.IsPlayerEffect);
        }
    }

    /// <summary>
    /// Applies all active outgoing-damage modifier effects to a damage value and consumes each one
    /// that fires. This includes OnPhysicalAttack, OnMagicAttack, and OnDealDamage triggers.
    /// Call this inside a card before calling TakeDamage.
    /// </summary>
    public int ModifyOutgoingDamage(int damage, bool isMagic, StatusEffectContext ctx)
    {
        StatusEffectTrigger relevantTrigger = isMagic
            ? StatusEffectTrigger.OnMagicAttack
            : StatusEffectTrigger.OnPhysicalAttack;

        // Iterate over a copy to safely handle removals during the callback
        var effectsCopy = new List<StatusEffectInstance>(activeEffects);
        for (int i = effectsCopy.Count - 1; i >= 0; i--)
        {
            StatusEffectInstance instance = effectsCopy[i];
            if (instance.Effect.Trigger != relevantTrigger && instance.Effect.Trigger != StatusEffectTrigger.OnDealDamage)
                continue;
            if (!activeEffects.Contains(instance))
                continue;

            damage = instance.Effect.ModifyOutgoingDamage(damage, isMagic, ctx, instance.RemainingDuration);
            if (instance.DecrementDuration() && activeEffects.Contains(instance))
                activeEffects.RemoveAt(activeEffects.IndexOf(instance));
            CombatManager.Instance.NotifyStatusEffectTriggered(instance.Effect, ctx.IsPlayerEffect);
        }
        return damage;
    }
    public int ModifyIncomingDamage(int damage, bool isMagic, StatusEffectContext ctx, bool consume = true)
    {
        // Iterate over a copy to safely handle removals during the callback
        var effectsCopy = new List<StatusEffectInstance>(activeEffects);
        for (int i = effectsCopy.Count - 1; i >= 0; i--)
        {
            StatusEffectInstance instance = effectsCopy[i];
            if (instance.Effect.Trigger != StatusEffectTrigger.OnReceiveDamage) continue;
            // Only process if the effect is still in the active list
            if (!activeEffects.Contains(instance))
                continue;

            damage = instance.Effect.ModifyIncomingDamage(damage, isMagic, ctx);
            if (consume && instance.DecrementDuration() && activeEffects.Contains(instance))
                activeEffects.Remove(instance);
            if (consume) CombatManager.Instance.NotifyStatusEffectTriggered(instance.Effect, ctx.IsPlayerEffect);
        }
        Debug.Log("Modified incoming damage: " + damage);
        return damage;
    }
    /// <summary>
    /// Returns true and consumes one remaining skip if a SkipTurn effect is active.
    /// Call at the very start of a turn to check whether it should be skipped.
    /// </summary>
    public bool ConsumeSkipTurn(StatusEffectContext ctx)
    {
        for (int i = 0; i < activeEffects.Count; i++)
        {
            StatusEffectInstance instance = activeEffects[i];
            if (instance.Effect.Trigger == StatusEffectTrigger.SkipTurn)
            {
                if (instance.DecrementDuration())
                    activeEffects.RemoveAt(i);
                CombatManager.Instance?.NotifyStatusEffectTriggered(instance.Effect, ctx.IsPlayerEffect);
                return true;
            }
        }
        return false;
    }
    public void RemoveEffectsThatExpireAtTurnEnd(bool isPlayerEffect)
    {
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            StatusEffectInstance instance = activeEffects[i];
            if (instance.Effect.Trigger != StatusEffectTrigger.OnPhysicalAttack &&
                instance.Effect.Trigger != StatusEffectTrigger.OnMagicAttack)
            {
                continue;
            }

            activeEffects.RemoveAt(i);
            if (CombatManager.Instance != null)
            {
                if (isPlayerEffect)
                {
                    CombatManager.Instance.NotifyPlayerStatusEffectRemoved(instance.Effect);
                }
                else
                {
                    CombatManager.Instance.NotifyEnemyStatusEffectRemoved(instance.Effect);
                }
            }
        }
    }

    public void RemoveEffect(StatusEffect effect)
    {
        for (int i = 0; i < activeEffects.Count; i++)
        {
            if (activeEffects[i].Effect == effect)
            {
                activeEffects.RemoveAt(i);
                return;
            }
        }
    }

    public void RemoveDebuffs(bool isPlayerEffect)
    {
        var removed = activeEffects.FindAll(i => i.Effect.TypeOfEffect == TypeOfEffect.Debuff);
        activeEffects.RemoveAll(i => i.Effect.TypeOfEffect == TypeOfEffect.Debuff);
        foreach (var instance in removed)
        {
            if (isPlayerEffect)
                CombatManager.Instance?.NotifyPlayerStatusEffectRemoved(instance.Effect);
            else
                CombatManager.Instance?.NotifyEnemyStatusEffectRemoved(instance.Effect);
        }
    }

    public StatusEffectSaveData[] CaptureState()
    {
        return activeEffects.ConvertAll(i => new StatusEffectSaveData
        {
            assetName = i.Effect.name,
            remainingDuration = i.RemainingDuration
        }).ToArray();
    }

    public void RestoreState(StatusEffectSaveData[] saved)
    {
        activeEffects.Clear();
        if (saved == null) return;
        StatusEffect[] templates = Resources.LoadAll<StatusEffect>("StatusEffects");
        foreach (var entry in saved)
        {
            if (entry == null) continue;
            StatusEffect effect = System.Array.Find(templates, e => e.name == entry.assetName);
            if (effect != null && (entry.remainingDuration > 0 || effect.IsPermanent))
                activeEffects.Add(new StatusEffectInstance(effect, entry.remainingDuration));
        }
    }
    public void DecreaseDurationOfAllEffects()
    {
        for (int i = activeEffects.Count - 1; i >= 0; i--)
        {
            StatusEffectInstance instance = activeEffects[i];
            if (instance.DecrementDuration())
                activeEffects.RemoveAt(i);
        }
    }
    public void SortEffectsByDuration()
    {
        var sorted = activeEffects.OrderBy(i => i.RemainingDuration).ToArray();
        activeEffects.Clear();
        activeEffects.AddRange(sorted);
    }
    /// <summary>Removes all active effects. Call when a battle ends or resets.</summary>
    public void Clear()
    {
        activeEffects.Clear();
    }
    public bool HasStatusEffectOfType<T>() where T : StatusEffect
    {
        foreach (var effectInstance in activeEffects)
        {
            if (effectInstance.Effect is T)
            {
                return true;
            }
        }
        return false;
    }
}

[System.Serializable]
public class StatusEffectSaveData
{
    public string assetName;
    public int remainingDuration;
}
