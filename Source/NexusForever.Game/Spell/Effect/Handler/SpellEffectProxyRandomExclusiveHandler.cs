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
    /// Casts one of several alternative spells, chosen at random using the weights encoded in DataBits.
    /// </summary>
    [SpellEffectHandler(SpellEffectType.ProxyRandomExclusive)]
    public class SpellEffectProxyRandomExclusiveHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        #region Dependency Injection

        private readonly IFactory<ISpellParameters> spellParametersFactory;

        public SpellEffectProxyRandomExclusiveHandler(
            IFactory<ISpellParameters> spellParametersFactory)
        {
            this.spellParametersFactory = spellParametersFactory;
        }

        #endregion

        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            var options = new (uint SpellId, uint Weight)[]
            {
                (data.DataBits00, data.DataBits01),
                (data.DataBits02, data.DataBits03),
                (data.DataBits04, data.DataBits05),
                (data.DataBits06, data.DataBits07),
                (data.DataBits08, data.DataBits09)
            }.Where(o => o.SpellId != 0 && o.Weight != 0).ToArray();

            if (options.Length == 0)
                return SpellEffectExecutionResult.Ok;

            uint totalWeight = (uint)options.Sum(o => o.Weight);
            uint roll = (uint)Random.Shared.Next(0, (int)totalWeight);

            uint cumulative = 0;
            uint chosenSpellId = options[^1].SpellId;
            foreach ((uint spellId, uint weight) in options)
            {
                cumulative += weight;
                if (roll < cumulative)
                {
                    chosenSpellId = spellId;
                    break;
                }
            }

            ISpellParameters parameters = spellParametersFactory.Resolve();
            parameters.ParentSpellInfo        = executionContext.Spell.Parameters.SpellInfo;
            parameters.RootSpellInfo          = executionContext.Spell.Parameters.RootSpellInfo;
            parameters.UserInitiatedSpellCast = false;
            target.CastSpell(chosenSpellId, parameters);

            return SpellEffectExecutionResult.Ok;
        }
    }
}
