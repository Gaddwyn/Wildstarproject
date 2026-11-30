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
    /// Attached by name (via `entity_script`) to "Barkblight Queen" (creature 27453) - the same creature
    /// already killed for quest 6305 "Queen of the Blight" objective 9679 (a standard Type=2 kill, completes
    /// generically). Its objective 13520 is additionally a QuestObjectiveType.VirtualCollect against
    /// VirtualItem 371 ("Barkblight Queen's Viscera") - confirmed via jabbithole this is looted from her,
    /// matching the same "VirtualCollect has no completion path anywhere in the codebase" gap fixed the same
    /// way for Psygill Mushroom/Elderoot Deathcap/Grove Guardian.
    /// </summary>
    /// <remarks>
    /// Originally implemented as a bare idle-wander loop with no combat reaction at all. Confirmed live this
    /// was wrong: the creature is supposed to retaliate when attacked, same as ordinary wildlife. Now extends
    /// CombatAI directly instead.
    /// </remarks>
    [ScriptFilterScriptName("BarkblightQueenEntityScript")]
    public class BarkblightQueenEntityScript : CombatAI
    {
        private const uint QueenViscereaVirtualItemId = 371;

        // matches the previous bare-wander behaviour - positioning isn't hand-authored for this creature
        protected override bool CanWander => true;

        private IPlayer lastAttacker;

        public BarkblightQueenEntityScript(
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
            lastAttacker?.QuestManager.ObjectiveUpdate(QuestObjectiveType.VirtualCollect, QueenViscereaVirtualItemId, 1u);
        }
    }
}
