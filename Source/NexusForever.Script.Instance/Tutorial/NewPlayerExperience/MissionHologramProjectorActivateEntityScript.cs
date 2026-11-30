using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the Mission Hologram Projector prop (creature 73743) that
    /// bridges the housing tutorial into the Arcterra "Servicing Circuitry" section. Its interaction is
    /// objective 21373 of "Lots in Store!" (quest 10540, "Right-click the Mission Hologram Projector ... to
    /// continue to the Mission Simulation").
    /// </summary>
    /// <remarks>
    /// TODO: objective 21373 is EnterZone-type (Data=4964); see the same TODO on
    /// <see cref="HousingHologramProjectorActivateEntityScript"/> - the teleport destination doesn't reliably
    /// resolve to the expected WorldZone, so the objective is progressed directly by id instead.
    /// </remarks>
    /// <remarks>
    /// Teleports first, then queues the cinematic once loading is confirmed complete - see the remarks on
    /// <see cref="HousingHologramProjectorActivateEntityScript"/> for why (queueing immediately after
    /// TeleportTo races the client's own loading screen and cuts playback short).
    /// </remarks>
    [ScriptFilterScriptName("MissionHologramProjectorActivateEntityScript")]
    public class MissionHologramProjectorActivateEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private const ushort WorldId = 3460;

        // near Circuit Switch - Obj0 (creature 73498), the first objective of "Servicing Circuitry"
        private const float DestinationX = 577.75f;
        private const float DestinationY = -425.9503f;
        private const float DestinationZ = 233.97064f;

        private const uint ContinueObjectiveId = 21373;

        private readonly ICinematicFactory cinematicFactory;

        public MissionHologramProjectorActivateEntityScript(ICinematicFactory cinematicFactory)
        {
            this.cinematicFactory = cinematicFactory;
        }

        public void OnActivate(IPlayer activator)
        {
            Continue(activator);
        }

        public void OnActivateCast(IPlayer activator)
        {
            Continue(activator);
        }

        private void Continue(IPlayer activator)
        {
            activator.QuestManager.ObjectiveUpdate(ContinueObjectiveId, 1u);
            activator.TeleportTo(WorldId, DestinationX, DestinationY, DestinationZ);
            activator.EnteredWorldCallback = () =>
                activator.CinematicManager.QueueCinematic(cinematicFactory.CreateCinematic<INoviceTutorialQuestingTransition>());
        }
    }
}
