using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.GameTable;
using NexusForever.Script.Template.AI;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the "Virtual Eldan Defense Construct" (creature 73499), the
    /// boss of "Deconstruct the Construct" (quest 10520). Periodically summons a rotating "Blade Vortex"
    /// telegraph hazard the player has to dodge, teaching the interrupt/avoidance skills built up over the
    /// rest of the combat training section. The kill objective (21296, KillCreature) progresses automatically
    /// through the existing generic kill-credit system, no extra scripting needed for that part.
    /// </summary>
    [ScriptFilterScriptName("EldanDefenseConstructEntityScript")]
    public class EldanDefenseConstructEntityScript : CombatAI
    {
        private enum Spell
        {
            // "[TELEGRAPH](ct) Humanoid 2H Sword (NPE ONLY) - Blade Vortex - Summon - Tier 1"
            BladeVortexSummon = 85453,
        }

        #region Dependency Injection

        private readonly IScriptEventFactory eventFactory;
        private readonly IScriptEventManager eventManager;

        public EldanDefenseConstructEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            IGameTableManager gameTableManager,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager,
            IAssetManager assetManager)
            : base(spellParametersFactory, gameTableManager, eventFactory, eventManager, assetManager)
        {
            this.eventFactory = eventFactory;
            this.eventManager = eventManager;
            this.eventManager.OnScriptEvent += OnScriptEvent;
        }

        #endregion

        protected override void UpdateAI(double lastTick)
        {
            base.UpdateAI(lastTick);
            eventManager.Update(lastTick);
        }

        private void OnScriptEvent(IScriptEvent scriptEvent, uint? _)
        {
            if (scriptEvent is IEntityCastEvent castEvent)
                OnEntityCastEvent(castEvent);
        }

        private void OnEntityCastEvent(IEntityCastEvent @event)
        {
            if ((Spell)@event.SpellId == Spell.BladeVortexSummon)
                eventManager.EnqueueEvent(TimeSpan.FromSeconds(15), @event);
        }

        public override void OnEnterCombat()
        {
            IEntityCastEvent bladeVortexEvent = eventFactory.CreateEvent<IEntityCastEvent>();
            bladeVortexEvent.Initialise(entity, Spell.BladeVortexSummon, false);
            eventManager.EnqueueEvent(TimeSpan.FromSeconds(6), bladeVortexEvent);
        }

        public override void OnLeaveCombat()
        {
            eventManager.CancelEvents();
        }
    }
}
