using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable;
using NexusForever.Script.Template.AI;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Attached by name (via `entity_script`) to "Grove Guardian" (creature 28002) placements. Quest 6298
    /// "Living Batteries" objective 9670 is a QuestObjectiveType.VirtualCollect against VirtualItem 86
    /// ("Living Core") - confirmed via jabbithole that Grove Guardians are the kill source (hostile,
    /// disposition_exile=0), matching the same "VirtualCollect has no completion path anywhere in the
    /// codebase" gap fixed the same way for Psygill Mushroom/Elderoot Deathcap.
    /// </summary>
    /// <remarks>
    /// Originally implemented as a bare idle-wander loop with no combat reaction at all. Confirmed live this
    /// was wrong: the creature is supposed to retaliate when attacked, same as ordinary wildlife. Now extends
    /// CombatAI directly instead.
    /// </remarks>
    [ScriptFilterScriptName("GroveGuardianEntityScript")]
    public class GroveGuardianEntityScript : CombatAI
    {
        private const uint LivingCoreVirtualItemId = 86;

        // matches the previous bare-wander behaviour - positioning isn't hand-authored for this creature
        protected override bool CanWander => true;

        private IPlayer lastAttacker;

        public GroveGuardianEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            IGameTableManager gameTableManager,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager,
            IAssetManager assetManager)
            : base(spellParametersFactory, gameTableManager, eventFactory, eventManager, assetManager)
        {
        }

        public override void OnHealthChange(IUnitEntity source, uint amount, DamageType? type)
        {
            if (source is IPlayer player)
                lastAttacker = player;

            // this creature's faction (311, "Gronyx") resolves Neutral toward players (confirmed against the
            // client GameTable, Faction2Relationship) - base.OnHealthChange's Hostile-only AggroEntity gate
            // would never let it retaliate. Real WildStar wildlife generally fights back once attacked even
            // when Neutral, so bypass that gate here rather than changing it for every CombatAI-using creature
            // in the game. Unlike Elderoot Deathcap this hasn't been confirmed live specifically for this
            // creature - flagging in case it turns out Grove Guardians are meant to stay passive even when hit.
            if (type is DamageType.Heal or null)
                return;

            AggroEntity(source, requireHostile: false);
        }

        public override void OnDeath()
        {
            lastAttacker?.QuestManager.ObjectiveUpdate(QuestObjectiveType.VirtualCollect, LivingCoreVirtualItemId, 1u);
        }
    }
}
