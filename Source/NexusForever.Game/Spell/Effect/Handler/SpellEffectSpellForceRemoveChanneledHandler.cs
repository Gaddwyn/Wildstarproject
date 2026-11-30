using Microsoft.Extensions.Logging;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Spell.Effect.Handler
{
    [SpellEffectHandler(SpellEffectType.SpellForceRemoveChanneled)]
    public class SpellEffectSpellForceRemoveChanneledHandler : SpellEffectSpellForceRemoveHandler
    {
        public SpellEffectSpellForceRemoveChanneledHandler(
            ILogger<SpellEffectSpellForceRemoveHandler> log)
            : base(log)
        {
        }
    }
}
