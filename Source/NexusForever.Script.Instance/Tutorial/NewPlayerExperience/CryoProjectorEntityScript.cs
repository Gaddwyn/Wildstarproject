using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.Reputation;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the Cryo Projector prop (creature 73745) that ends
    /// "Deconstruct the Construct" (quest 10520, objective 21298, "Right-click ... to end the simulation and
    /// wake from cryosleep"). Auto-completes the quest since the in-world receiver (Dorian Walker) isn't
    /// conveniently placed near this exit point. Queues the cryo-wakeup/mystery-voice cinematic, matching the
    /// real client's flow straight from the boss fight into this scene.
    /// </summary>
    /// <remarks>
    /// TODO: objective 21298 is EnterZone-type; see the same TODO on
    /// <see cref="HousingHologramProjectorActivateEntityScript"/> - progressed directly by id instead of
    /// relying on the teleport destination resolving to the expected WorldZone.
    /// </remarks>
    /// <remarks>
    /// Teleports first, then queues the cinematic(s) once loading is confirmed complete - see the remarks on
    /// <see cref="HousingHologramProjectorActivateEntityScript"/> for why (queueing immediately after
    /// TeleportTo races the client's own loading screen and cuts playback short). Only the first
    /// QueueCinematic call needs deferring - the second (Dominion welcome) is chained behind it via the
    /// client's own cinematic-ended acknowledgement, which isn't subject to the same race.
    /// </remarks>
    [ScriptFilterScriptName("CryoProjectorEntityScript")]
    public class CryoProjectorEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private const ushort WorldId = 3460;

        // near Professor Rhoda Wellspring, the first objective of "Bon Voyage"
        private const float DestinationX = -4299.993f;
        private const float DestinationY = -446.80008f;
        private const float DestinationZ = -4106.209f;

        private const uint WakeUpObjectiveId = 21298;
        private const ushort DeconstructTheConstructQuestId = 10520;

        private readonly ICinematicFactory cinematicFactory;

        public CryoProjectorEntityScript(ICinematicFactory cinematicFactory)
        {
            this.cinematicFactory = cinematicFactory;
        }

        public void OnActivate(IPlayer activator)
        {
            WakeUp(activator);
        }

        public void OnActivateCast(IPlayer activator)
        {
            WakeUp(activator);
        }

        private void WakeUp(IPlayer activator)
        {
            activator.QuestManager.ObjectiveUpdate(WakeUpObjectiveId, 1u);
            activator.TeleportTo(WorldId, DestinationX, DestinationY, DestinationZ);

            activator.EnteredWorldCallback = () =>
            {
                activator.CinematicManager.QueueCinematic(cinematicFactory.CreateCinematic<INoviceTutorialCryoWakeUp>());

                // no confirmed Exile equivalent text was found for this welcome cinematic - see the remarks on
                // NoviceTutorialDepartureWelcome
                if (activator.Faction1 == Faction.Dominion)
                    activator.CinematicManager.QueueCinematic(cinematicFactory.CreateCinematic<INoviceTutorialDepartureWelcome>());
            };

            if (activator.QuestManager.GetQuestState(DeconstructTheConstructQuestId) == QuestState.Achieved)
                activator.QuestManager.QuestCompleteAuto(DeconstructTheConstructQuestId);
        }
    }
}
