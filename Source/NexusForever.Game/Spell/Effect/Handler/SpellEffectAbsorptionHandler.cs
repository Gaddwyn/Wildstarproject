using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.Network.World.Message.Static;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Effect.Handler
{
    /// <summary>
    /// Restore a flat amount of shield capacity, distinct from <see cref="SpellEffectType.HealShields"/> which uses the damage/heal formula.
    /// </summary>
    /// <remarks>
    /// TODO: DataBits00 assumed to be a flat shield amount; unconfirmed against authentic client data.
    /// The timed ones (the Aegis 4 Defense System of the Weapon Lockbox: 20 s, DataBits00 = the float 1.0, ParameterValue 120 per level, DataBits04 = 7 for the Physical, Magic and Tech
    /// damage the tooltip lists) are taken to be a pool of damage absorbed before the shield: the amount (the level times the parameter, times DataBits00) is a guess. All the damage types
    /// are absorbed, whatever DataBits04 says.
    /// </remarks>
    [SpellEffectHandler(SpellEffectType.Absorption)]
    public class SpellEffectAbsorptionHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>, ISpellEffectRemoveHandler<ISpellEffectDefaultData>
    {
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (!target.IsAlive)
                return SpellEffectExecutionResult.PreventEffect;

            if (info.Entry.DurationTime > 0u)
            {
                float amount = 0f;
                for (int i = 0; i < info.Entry.ParameterType.Length; i++)
                    if (info.Entry.ParameterType[i] == SpellEffectParameterType.PerLevel)
                        amount += executionContext.Spell.Caster.Level * info.Entry.ParameterValue[i];

                target.DamageAbsorption = (uint)(amount * BitConverter.UInt32BitsToSingle(data.DataBits00));
                return SpellEffectExecutionResult.Ok;
            }

            target.Shield += data.DataBits00;
            return SpellEffectExecutionResult.Ok;
        }

        public void Remove(ISpell spell, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (info.Entry.DurationTime > 0u)
                target.DamageAbsorption = 0u;
        }
    }
}
