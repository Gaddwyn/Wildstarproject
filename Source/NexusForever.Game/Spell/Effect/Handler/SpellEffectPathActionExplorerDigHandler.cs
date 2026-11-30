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
    /// Explorer path "Searching" cast - one of 4 variant spells depending on the client's search radius band.
    /// Intentionally a no-op here: the client runs the actual search/hot-cold minigame locally and reports
    /// its own result via the separate ClientPathExplorerCastSearching packet (handled in
    /// PathManager.ReportExplorerSearching), not through this spell effect resolving.
    /// </summary>
    [SpellEffectHandler(SpellEffectType.PathActionExplorerDig)]
    public class SpellEffectPathActionExplorerDigHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            return SpellEffectExecutionResult.Ok;
        }
    }
}
