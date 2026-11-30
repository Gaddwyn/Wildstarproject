using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Entity;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Effect.Handler
{
    /// <summary>
    /// The Advanced and Expert Riding Licenses (items 49296 and 49297, spells 60333 and 60338) teach the Riding Skill passives 75441 and 75442 with this effect (and end with a Disembark effect,
    /// <see cref="SpellEffectDisembarkHandler"/>).
    /// </summary>
    /// <remarks>
    /// Neither effect had a handler: the licence was used up and the speed of the mounts did not change (the contribution of djjuno, NexusForever pull request 599). The spell is cast when it
    /// is a passive made only of property modifiers (<see cref="SpellManager.IsLearnedPassive"/>), they are not saved and the spell manager casts them again at login.
    /// </remarks>
    [SpellEffectHandler(SpellEffectType.AddSpell)]
    public class SpellEffectAddSpellHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        #region Dependency Injection

        private readonly IGameTableManager gameTableManager;

        public SpellEffectAddSpellHandler(
            IGameTableManager gameTableManager)
        {
            this.gameTableManager = gameTableManager;
        }

        #endregion

        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (target is not IPlayer player)
                return SpellEffectExecutionResult.Ok;

            Spell4Entry spell4Entry = gameTableManager.Spell4.GetEntry(data.DataBits00);
            if (spell4Entry == null)
                return SpellEffectExecutionResult.Ok;

            if (player.SpellManager.GetSpell(spell4Entry.Spell4BaseIdBaseSpell) == null)
                player.SpellManager.AddSpell(spell4Entry.Spell4BaseIdBaseSpell, (byte)Math.Max(1u, spell4Entry.TierIndex));

            if (SpellManager.IsLearnedPassive(spell4Entry.Id))
            {
                player.CastSpell(spell4Entry.Id, new SpellParameters
                {
                    UserInitiatedSpellCast = false
                });
            }

            return SpellEffectExecutionResult.Ok;
        }
    }
}
