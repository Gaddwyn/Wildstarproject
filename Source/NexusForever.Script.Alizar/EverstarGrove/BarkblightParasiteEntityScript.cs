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
    /// Attached by name (via `entity_script`) to "Barkblight Feeder" (27449), "Barkblight Biter" (27451) and
    /// "Barkblight Horror" (27452) placements - the barkblight variants actually placed in Everstar Grove out
    /// of the full source list jabbithole lists for quest 6303 "A Plagued Forest" (Feeder, Biter, Spawnling,
    /// Savager, Queen, Horror - Spawnling/Savager have no placements here, Queen is the separate quest 6305
    /// boss). Objective 9684 is a QuestObjectiveType.VirtualCollect against VirtualItem 88 ("Barkblight
    /// Gland"), matching the same unimplemented-VirtualCollect gap fixed for Psygill Mushroom/Elderoot
    /// Deathcap/Grove Guardian/Barkblight Queen.
    /// </summary>
    /// <remarks>
    /// Originally implemented as a bare idle-wander loop with no combat reaction at all. Confirmed live this
    /// was wrong: the creature is supposed to retaliate when attacked, same as ordinary wildlife. Now extends
    /// CombatAI directly instead.
    /// </remarks>
    [ScriptFilterScriptName("BarkblightParasiteEntityScript")]
    public class BarkblightParasiteEntityScript : CombatAI
    {
        private const uint BarkblightGlandVirtualItemId = 88;

        // matches the previous bare-wander behaviour - positioning isn't hand-authored for this creature
        protected override bool CanWander => true;

        private IPlayer lastAttacker;

        public BarkblightParasiteEntityScript(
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
            base.OnHealthChange(source, amount, type);

            if (source is IPlayer player)
                lastAttacker = player;
        }

        public override void OnDeath()
        {
            lastAttacker?.QuestManager.ObjectiveUpdate(QuestObjectiveType.VirtualCollect, BarkblightGlandVirtualItemId, 1u);
        }
    }
}
