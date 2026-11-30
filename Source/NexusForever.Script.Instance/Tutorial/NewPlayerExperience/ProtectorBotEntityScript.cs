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
    /// Attached by name (via `entity_script`) to the "(NPE Boss) Protector Bot - Plasma Sweep" adds
    /// (creature 73597) that fight alongside the Eldan Defense Construct in "Deconstruct the Construct"
    /// (quest 10520). Periodically performs its "Plasma Sweep" telegraph/forced-move combo.
    /// </summary>
    [ScriptFilterScriptName("ProtectorBotEntityScript")]
    public class ProtectorBotEntityScript : CombatAI
    {
        private enum Spell
        {
            // "[TELEGERAPH](ct) (NPE Boss) Protector Bot - Plasma Sweep - complex - Tier 1"
            PlasmaSweep = 85550,
        }

        #region Dependency Injection

        private readonly IScriptEventFactory eventFactory;
        private readonly IScriptEventManager eventManager;

        public ProtectorBotEntityScript(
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
            if ((Spell)@event.SpellId == Spell.PlasmaSweep)
                eventManager.EnqueueEvent(TimeSpan.FromSeconds(12), @event);
        }

        public override void OnEnterCombat()
        {
            IEntityCastEvent plasmaSweepEvent = eventFactory.CreateEvent<IEntityCastEvent>();
            plasmaSweepEvent.Initialise(entity, Spell.PlasmaSweep, false);
            eventManager.EnqueueEvent(TimeSpan.FromSeconds(4), plasmaSweepEvent);
        }

        public override void OnLeaveCombat()
        {
            eventManager.CancelEvents();
        }
    }
}
