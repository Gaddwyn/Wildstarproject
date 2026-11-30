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
    /// Removes active crowd control from the target.
    /// </summary>
    /// <remarks>
    /// TODO: DataBits00 is assumed to distinguish dispelling debuffs vs buffs (seen with values 1 and 2
    /// across different spells) but this is unconfirmed; this clears all tracked CC states regardless.
    /// </remarks>
    [SpellEffectHandler(SpellEffectType.SpellDispel)]
    public class SpellEffectSpellDispelHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            foreach (var state in target.CrowdControlManager.GetCCStates().ToList())
                target.CrowdControlManager.RemoveCCEffect(state);

            return SpellEffectExecutionResult.Ok;
        }
    }
}
