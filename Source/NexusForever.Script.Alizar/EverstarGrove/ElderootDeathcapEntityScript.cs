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
    /// Attached by name (via `entity_script`) to "Elderoot Deathcap" (creature 36173) placements. Quest 7499/8804
    /// "The Arboretum" objective is a QuestObjectiveType.VirtualCollect against VirtualItem 383 ("Psygill
    /// Mushroom") - confirmed via jabbithole (https://www.jabbithole.com/quests/the-arboretum-8804) that these
    /// mushrooms are gathered by killing Elderoot Deathcaps, not by interacting with the decorative mushroom
    /// props scattered around Exo-Lab 71 (an earlier, incorrect approach based on the prop's name alone).
    /// </summary>
    /// <remarks>
    /// Originally implemented as a bare idle-wander loop with no combat reaction at all ("pure quest-kill
    /// target" - it dies in a single hit, so it never needed to fight back to be killable). Confirmed live this
    /// was wrong: the creature is supposed to retaliate when attacked, same as ordinary wildlife. Now extends
    /// CombatAI directly instead.
    /// </remarks>
    [ScriptFilterScriptName("ElderootDeathcapEntityScript")]
    public class ElderootDeathcapEntityScript : CombatAI
    {
        private const uint PsygillMushroomVirtualItemId = 383;

        // matches the previous bare-wander behaviour - positioning isn't hand-authored for this creature
        protected override bool CanWander => true;

        private IPlayer lastAttacker;

        public ElderootDeathcapEntityScript(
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

            // this creature's faction (498, "Rootbrute") resolves Neutral toward players (confirmed against
            // the client GameTable, Faction2Relationship) - base.OnHealthChange's Hostile-only AggroEntity gate
            // would never let it retaliate, but confirmed live it's supposed to fight back once attacked.
            // Bypass that gate here rather than changing it for every CombatAI-using creature in the game.
            if (type is DamageType.Heal or null)
                return;

            AggroEntity(source, requireHostile: false);
        }

        public override void OnDeath()
        {
            lastAttacker?.QuestManager.ObjectiveUpdate(QuestObjectiveType.VirtualCollect, PsygillMushroomVirtualItemId, 1u);
        }
    }
}
