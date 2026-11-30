using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Reward;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;

namespace NexusForever.Game.Spell.Effect.Handler
{
    /// <remarks>
    /// Only the experience (reward property <see cref="RewardPropertyType.XP"/>) is handled: DataBits00 is the reward property and DataBits02 the float that is added to the multiplier of
    /// what it rewards (0.1 on the three Experience Stations of the Settler, for 10, 20 and 30 minutes). DataBits05 (60) is not used. Guessed from those spells, nothing else
    /// confirms it.
    /// </remarks>
    [SpellEffectHandler(SpellEffectType.RewardPropertyModifier)]
    public class SpellEffectRewardPropertyModifierHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>, ISpellEffectRemoveHandler<ISpellEffectDefaultData>
    {
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (target is IPlayer player && data.DataBits00 == (uint)RewardPropertyType.XP)
                player.XpManager.SpellXpModifier += BitConverter.UInt32BitsToSingle(data.DataBits02);

            return SpellEffectExecutionResult.Ok;
        }

        public void Remove(ISpell spell, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (target is IPlayer player && data.DataBits00 == (uint)RewardPropertyType.XP)
                player.XpManager.SpellXpModifier = Math.Max(player.XpManager.SpellXpModifier - BitConverter.UInt32BitsToSingle(data.DataBits02), 0f);
        }
    }
}
