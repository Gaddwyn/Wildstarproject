using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Entity;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;

namespace NexusForever.Game.Spell.Effect.Handler
{
    [SpellEffectHandler(SpellEffectType.UnitPropertyModifier)]
    public class SpellEffectUnitPropertyModifierHandler : ISpellEffectApplyHandler<ISpellEffectUnitPropertyModifierData>, ISpellEffectRemoveHandler<ISpellEffectUnitPropertyModifierData>
    {
        /// <summary>
        /// Spells whose every cast is a stack of its own, up to the cap of their stack group, instead of replacing the modifier of the previous cast.
        /// </summary>
        /// <remarks>
        /// "PathExplorer Trailblazing - x5 Stackable Runspeed Travel Buff" (46279), what the Explorer Trailblazing flags give: run speed x1.3 and mount speed
        /// x1.15 for 10 seconds, up to five times (stack group 941) which makes a multiplier of about 3.7 on foot. Only the spells that are known to be meant
        /// to stack are listed: 1302 spells with a property modifier have a stack cap above one, mostly combat buffs that do not behave this way here.
        /// TODO: the stack count is not shared by the casts the way retail does it, a new stack does not refresh the older ones, each one ends after its own
        /// 10 seconds. Not compared to retail.
        /// </remarks>
        private static readonly HashSet<uint> StackedSpell4Ids = [46279u];

        private const uint StackedModifierFlag = 0x80000000u;

        /// <summary>
        /// Return the key the modifier of the supplied spell is stored under on the target: the spell id, or one that is unique to the cast for the spells that stack.
        /// </summary>
        private static uint GetModifierKey(ISpell spell)
        {
            uint spell4Id = spell.Parameters.SpellInfo.Entry.Id;
            return StackedSpell4Ids.Contains(spell4Id) ? StackedModifierFlag | spell.CastingId : spell4Id;
        }

        /// <summary>
        /// End the oldest stacks of the supplied spell on the target that do not fit in the stack cap together with the stack that is being added.
        /// </summary>
        private static void LimitStacks(ISpell spell, IUnitEntity target)
        {
            uint cap = spell.Parameters.SpellInfo.StackGroup?.StackCap ?? 1u;

            List<ISpell> others = target.GetSpellsByEffect(SpellEffectType.UnitPropertyModifier)
                .Where(s => s != spell && s.Spell4Id == spell.Spell4Id && !s.IsFinished)
                .ToList();

            for (int i = 0; i < others.Count - (int)(cap - 1u); i++)
                others[i].Finish();
        }

        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectUnitPropertyModifierData data)
        {
            // TODO: I suppose these could be cached somewhere instead of generating them every single effect?
            var modifier = new SpellPropertyModifier(data.Property, data.Priority, data.PercentageModifier, data.FlatValueModifier, data.LevelScalingModifier);
            uint key = GetModifierKey(executionContext.Spell);
            if (key != executionContext.Spell.Parameters.SpellInfo.Entry.Id)
                LimitStacks(executionContext.Spell, target);

            target.AddSpellModifierProperty(modifier, key);

            // TODO: not sure if there is a better place for this...
            if (data.Property == Property.InterruptArmorThreshold)
            {
                if (target.MaxInterruptArmour == -1)
                    target.InterruptArmour = 0;
                else
                    target.InterruptArmour = target.MaxInterruptArmour;
            }

            return SpellEffectExecutionResult.Ok;
        }

        /// <summary>
        /// Handle <see cref="ISpell"/> effect remove on <see cref="IUnitEntity"/> target.
        /// </summary>
        public void Remove(ISpell spell, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectUnitPropertyModifierData data)
        {
            // the target can be gone by the time the effect ends (left the map, logged out), there is nothing left to remove from it
            target?.RemoveSpellProperty(data.Property, GetModifierKey(spell));
        }
    }
}
