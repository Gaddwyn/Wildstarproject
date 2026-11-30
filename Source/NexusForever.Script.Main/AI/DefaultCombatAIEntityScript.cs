using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Spell;
using NexusForever.GameTable;
using NexusForever.Script.Template.AI;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Main.AI
{
    /// <summary>
    /// Fallback attached programmatically (via <see cref="NexusForever.Game.Entity.CreatureEntity.Initialise"/>)
    /// to any creature that didn't match a named entity_script or a creature id filtered script - which, prior
    /// to this, was the vast majority of creatures in the game, leaving them with no script at all and unable to
    /// react in any way to being attacked. <see cref="CombatAI"/> already no-ops for creatures that aren't
    /// hostile to whoever damaged/approached them (see its faction disposition checks), so this is safe to
    /// apply broadly rather than only to creatures explicitly authored with a combat script.
    /// </summary>
    [ScriptFilterScriptName("DefaultCombatAIEntityScript")]
    public class DefaultCombatAIEntityScript : CombatAI
    {
        // ordinary wildlife/monsters with no dedicated script - unlike named boss scripts, their positioning
        // isn't hand-authored, so it's safe to let them idle-wander outside combat
        protected override bool CanWander => true;

        public DefaultCombatAIEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            IGameTableManager gameTableManager,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager,
            IAssetManager assetManager)
            : base(spellParametersFactory, gameTableManager, eventFactory, eventManager, assetManager)
        {
        }
    }
}
