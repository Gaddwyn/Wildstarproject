using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the Housing Hologram Projector prop (creature 73741) that
    /// bridges combat training into the housing tutorial section. Its interaction is objective 21344 of
    /// "A Claim to Stake" (quest 10525, "Right-click the Housing Hologram Projector ... to continue to the
    /// Protostar Model Skyplot"). Quest 10525 has a real in-world giver (Dorian Walker, creature 73491,
    /// placed right next to this projector) with normal QuestIdGiven data, so unlike the earlier tutorial
    /// quests this one doesn't need to be granted manually here.
    /// </summary>
    /// <remarks>
    /// TODO: objective 21344 is EnterZone-type (Data=4965), which was expected to progress automatically via
    /// the generic zone-change quest hook once teleported near the housing area - in practice the teleport
    /// destination apparently doesn't resolve to WorldZone 4965, so the objective never fired. Progressing it
    /// directly by id on activation instead, bypassing the zone-detection dependency entirely.
    /// </remarks>
    /// <remarks>
    /// Teleports first, then queues the cinematic once the client has actually finished loading into the
    /// destination map (via <see cref="IPlayer.EnteredWorldCallback"/>, fired from
    /// <see cref="IPlayer.OnEnteredWorld"/>). TeleportTo only enqueues the map change - it doesn't complete
    /// synchronously - so queueing the cinematic immediately afterwards races the client's own loading screen:
    /// the cinematic packets play out against wall-clock time while the client is still busy loading, and by
    /// the time loading finishes and the client is actually free to render, most of the cinematic's duration
    /// has already elapsed, cutting playback short (observed in-game: cinematic ends after ~3s instead of
    /// playing the full duration). Deferring the queue call to fire only once loading is confirmed complete
    /// avoids that race entirely.
    /// </remarks>
    [ScriptFilterScriptName("HousingHologramProjectorActivateEntityScript")]
    public class HousingHologramProjectorActivateEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private const ushort WorldId = 3460;

        // real landing platform for "A Claim to Stake" - confirmed by the user directly in-game.
        private const float DestinationX = 1398f;
        private const float DestinationY = -494.42343f;
        private const float DestinationZ = 240f;

        private const uint ContinueObjectiveId = 21344;

        private readonly ICinematicFactory cinematicFactory;

        public HousingHologramProjectorActivateEntityScript(ICinematicFactory cinematicFactory)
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
                activator.CinematicManager.QueueCinematic(cinematicFactory.CreateCinematic<INoviceTutorialHousingProjector>());
        }
    }
}
