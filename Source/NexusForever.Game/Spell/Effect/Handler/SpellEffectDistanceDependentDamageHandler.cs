using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Spell.Proc;
using NexusForever.Game.Static.Spell;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Effect.Handler
{
    /// <remarks>
    /// Same base value formula as <see cref="SpellEffectType.Damage"/>. TODO: neither distance falloff nor
    /// distribution across multiple targets is implemented yet, this behaves identically to a plain Damage
    /// effect for now.
    /// </remarks>
    [SpellEffectHandler(SpellEffectType.DistanceDependentDamage)]
    public class SpellEffectDistanceDependentDamageHandler : SpellEffectDamageHandler
    {
        public SpellEffectDistanceDependentDamageHandler(
            IFactory<IDamageCalculator> damageCalculatorFactory,
            IFactory<IProcParameters> procParameterFactory)
            : base(damageCalculatorFactory, procParameterFactory)
        {
        }
    }
}
