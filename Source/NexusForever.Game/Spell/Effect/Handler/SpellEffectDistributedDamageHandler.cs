using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Spell.Proc;
using NexusForever.Game.Static.Spell;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Effect.Handler
{
    [SpellEffectHandler(SpellEffectType.DistributedDamage)]
    public class SpellEffectDistributedDamageHandler : SpellEffectDamageHandler
    {
        public SpellEffectDistributedDamageHandler(
            IFactory<IDamageCalculator> damageCalculatorFactory,
            IFactory<IProcParameters> procParameterFactory)
            : base(damageCalculatorFactory, procParameterFactory)
        {
        }
    }
}
