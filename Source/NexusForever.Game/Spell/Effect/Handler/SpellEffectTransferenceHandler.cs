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
    /// Life drain: damages the target and heals the caster for the same amount.
    /// </summary>
    [SpellEffectHandler(SpellEffectType.Transference)]
    public class SpellEffectTransferenceHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        #region Dependency Injection

        private readonly IFactory<IDamageCalculator> damageCalculatorFactory;

        public SpellEffectTransferenceHandler(
            IFactory<IDamageCalculator> damageCalculatorFactory)
        {
            this.damageCalculatorFactory = damageCalculatorFactory;
        }

        #endregion

        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (!target.CanAttack(executionContext.Spell.Caster))
                return SpellEffectExecutionResult.PreventEffect;

            IDamageCalculator damageCalculator = damageCalculatorFactory.Resolve();
            damageCalculator.CalculateDamage(executionContext, target, info);

            // CalculateDamage returns without populating info.Damage when the attack is deflected
            if (info.Damage == null)
                return SpellEffectExecutionResult.Ok;

            target.TakeDamage(executionContext.Spell.Caster, info.Damage);

            if (executionContext.Spell.Caster.IsAlive)
                executionContext.Spell.Caster.ModifyHealth(info.Damage.AdjustedDamage, DamageType.Heal, executionContext.Spell.Caster);

            return SpellEffectExecutionResult.Ok;
        }
    }
}
