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
    /// <remarks>
    /// TODO: DataBits00 assumed to be a flat threat delta; unconfirmed against authentic client data.
    /// </remarks>
    [SpellEffectHandler(SpellEffectType.ThreatModification)]
    public class SpellEffectThreatModificationHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (!target.IsAlive)
                return SpellEffectExecutionResult.PreventEffect;

            target.ThreatManager.UpdateThreat(executionContext.Spell.Caster, (int)data.DataBits00);
            return SpellEffectExecutionResult.Ok;
        }
    }
}
