using System.Collections.Generic;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Reputation;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the 3 "Explosive Sim-Mine" props (creatures 73463/73667/73668)
    /// used by the "Detonate the mine" objectives of "The Face of the Enemy" (10518 Exile / 10524 Dominion).
    /// </summary>
    /// <remarks>
    /// TODO: the client's QuestObjective table has incorrect `Data` values for 2 of the 3 "Detonate" objectives
    /// in both quest variants (e.g. Exile objective 21340 has Data=0, Dominion objective 21314 has Data=73494
    /// instead of 73667) - so the generic ActivateEntity objective-type pipeline (which matches by creature id)
    /// can never satisfy them. Progressing the objectives directly by id below works around this.
    /// </remarks>
    [ScriptFilterScriptName("ExplosiveMineEntityScript")]
    public class ExplosiveMineEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // "Dismantle Explosive Mine - Tier 1" - a 2 second channelled cast (the red "defusing" progress ring),
        // RavelSignal effects driving the explosion animation client-side once it completes
        private const uint DetonateSpellId = 85452;
        private static readonly TimeSpan DetonateCastTime = TimeSpan.FromSeconds(2);

        // creature id -> (Exile objective id, Dominion objective id)
        private static readonly Dictionary<uint, (uint Exile, uint Dominion)> ObjectiveByCreatureId = new()
        {
            [73463] = (21287, 21313),
            [73667] = (21340, 21314),
            [73668] = (21318, 21315),
        };

        private IWorldEntity entity;

        private readonly IFactory<ISpellParameters> spellParametersFactory;
        private readonly IScriptEventFactory eventFactory;
        private readonly IScriptEventManager eventManager;

        public ExplosiveMineEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager)
        {
            this.spellParametersFactory = spellParametersFactory;
            this.eventFactory           = eventFactory;
            this.eventManager           = eventManager;
        }

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        public void Update(double lastTick)
        {
            eventManager.Update(lastTick);
        }

        public void OnActivate(IPlayer activator)
        {
            Detonate(activator);
        }

        public void OnActivateCast(IPlayer activator)
        {
            Detonate(activator);
        }

        private void Detonate(IPlayer activator)
        {
            if (!ObjectiveByCreatureId.TryGetValue(entity.CreatureId, out (uint Exile, uint Dominion) objectiveIds))
                return;

            ISpellParameters parameters = spellParametersFactory.Resolve();
            parameters.PrimaryTargetId = entity.Guid;
            activator.CastSpell(DetonateSpellId, parameters);

            uint objectiveId = activator.Faction1 == Faction.Dominion ? objectiveIds.Dominion : objectiveIds.Exile;
            activator.QuestManager.ObjectiveUpdate(objectiveId, 1u);

            // don't despawn until the 2 second dismantle cast has actually finished playing out, otherwise
            // the target disappears mid-channel and the explosion animation never gets a chance to fire
            IActionScriptEvent despawnEvent = eventFactory.CreateEvent<IActionScriptEvent>();
            despawnEvent.Initialise(() => entity.RemoveFromMap());
            eventManager.EnqueueEvent(DetonateCastTime, despawnEvent);
        }
    }
}
