using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;

namespace NexusForever.Game.Spell.Effect.Handler
{
    /// <summary>
    /// Gives progress to an achievement of the player that the spell hits (the avalanche of the Northern Wilds, "Snow Smash" 3504: "Knockdown - Avalanche Proxy" 26298).
    /// </summary>
    /// <remarks>
    /// The first data is the id of the achievement and the second the progress that it gets, 1 when it is 0: that is what the effects of the client data have. Nothing else about
    /// the effect is known, no other use of it was checked.
    /// </remarks>
    [SpellEffectHandler(SpellEffectType.AchievementAdvance)]
    public class SpellEffectAchievementAdvanceHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (target is IPlayer player)
                player.AchievementManager.UpdateAchievement(player, (ushort)data.DataBits00, data.DataBits01 != 0u ? data.DataBits01 : 1u);

            return SpellEffectExecutionResult.Ok;
        }
    }
}
