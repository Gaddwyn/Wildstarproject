using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.PlayerPath;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using Path = NexusForever.Game.Static.PlayerPath.Path;

namespace NexusForever.Game.Spell.Effect.Handler
{
    /// <remarks>
    /// TODO: DataBits00 is assumed to be a flat amount of Path experience, the other data bits are not used. The client data that uses this effect agrees with
    /// it: "Uncovering Discovery" (7105 and 83956) has 1, "PvP - Path XP Reward" 10 and "PTR Path Level Up" 30, which is the experience the second level of
    /// the Explorer path asks for. Not compared to retail.
    /// </remarks>
    [SpellEffectHandler(SpellEffectType.PathXpModify)]
    public class SpellEffectPathXpModifyHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (target is not IPlayer player || player.Path == Path.None || data.DataBits00 == 0u)
                return SpellEffectExecutionResult.Ok;

            player.PathManager.AddXp(data.DataBits00);
            return SpellEffectExecutionResult.Ok;
        }
    }
}
