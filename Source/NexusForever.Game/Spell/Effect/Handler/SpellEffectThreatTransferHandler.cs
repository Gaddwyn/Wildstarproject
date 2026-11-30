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
    /// Classic "taunt": forces the target to treat the caster as its highest threat.
    /// </summary>
    [SpellEffectHandler(SpellEffectType.ThreatTransfer)]
    public class SpellEffectThreatTransferHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (!target.IsAlive || !target.ThreatManager.IsThreatened)
                return SpellEffectExecutionResult.PreventEffect;

            IUnitEntity caster = executionContext.Spell.Caster;
            uint topThreat     = target.ThreatManager.GetTopHostile()?.Threat ?? 0u;
            uint casterThreat  = target.ThreatManager.GetHostile(caster.Guid)?.Threat ?? 0u;

            if (topThreat >= casterThreat)
                target.ThreatManager.UpdateThreat(caster, (int)(topThreat - casterThreat) + 1);

            return SpellEffectExecutionResult.Ok;
        }
    }
}
