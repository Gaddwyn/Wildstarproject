using System.Numerics;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "Ship Controls" (27196, "ship controls - q3963 northern wilds") inside the two Dominion shuttles of Camp Icefury: activating them for "More Important Than Revenge" (3963, "Activate the Ship
    /// Controls inside one of the Dominion ships in Camp Icefury") finishes the objective, plays the departure of the shuttles (<see cref="INorthernWildsShuttlesDeparture"/>) and takes the player to Tremor
    /// Ridge in Algoroc, where Deadeye Brightland waits to receive the quest.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (from the video "Leveling Up in Wildstar - Ep. 03 - Arrival in Algoroc" by Meems and the client data): the controls have the activation spell 32386, "Depart Northern Wilds - Yes/No
    /// CSI" ("Exiting"), the objective 5201 has no creature (a type 5 with Data 0: the creature ids of the generic dispatch never match it), the quest's completion text is "Report to Deadeye Brightland at
    /// Tremor Ridge in Algoroc" (the receiver is the location 12354, (3832.9, -1018.1, -4642.2) of the world 51), and in the video the scene of the lifting shuttles is followed by a black screen and the
    /// character on a hillside of Algoroc below a big ship, who runs south to the camp of Tremor Ridge.
    /// </para>
    /// <para>
    /// TODO: not compared to retail. The place where the player arrives is a guess from the video and the entities of Algoroc: next to the ship that carries the return controls (45102), 160 units
    /// north of Deadeye Brightland (the first version put the player on Deadeye, the player of the test said it was not the right place). The journey is for any player that the client lets use the
    /// controls (the objective is only done by one that is on the quest).
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(27196)]
    public class ShipControlsEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // "More Important Than Revenge", and its objective "Activate the Ship Controls"
        private const ushort QuestId = 3963;
        private const uint ActivateControlsObjectiveId = 5201u;

        // Algoroc: where the shuttle lands, at the Ship Controls (45102, "Algoroc to Northern Wilds") and the Dominion Transport (69781) at (3830, -996, -4479) and (3815, -993, -4486), between the two
        // Tremor Ridge Guards (20453) at (3827, -1001, -4495) and (3835, -1001, -4492): the video shows the character arrive on the ground below a big ship and run south to the camp, where
        // Deadeye Brightland (the receiver of the quest, WorldLocation2 12354, (3832.9, -1018.1, -4642.2)) waits. The first version took the player onto Deadeye himself.
        private const ushort AlgorocWorldId = 51;
        private static readonly Vector3 LandingPad = new(3831.0f, -1001.4f, -4497.5f);

        // a player that was sent the cinematic: the objective is only done when it is over (and the player is only taken then)
        private static readonly TimeSpan CinematicLength = TimeSpan.FromSeconds(40d);
        private static readonly Dictionary<uint, DateTime> watching = [];

        private readonly ICinematicFactory cinematicFactory;

        public ShipControlsEntityScript(
            ICinematicFactory cinematicFactory)
        {
            this.cinematicFactory = cinematicFactory;
        }

        public void OnLoad(IWorldEntity owner)
        {
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            // the objective is only done by a player that is on the quest; the controls take any player that the client lets activate them (the first version did nothing for the others: the player of the
            // test saw the question "go to Algoroc?", said yes and nothing happened, the quest was not in the state that the script wanted)
            bool onQuest = activator.QuestManager.GetActiveQuest(QuestId)?.State == QuestState.Accepted;

            if (watching.TryGetValue(activator.Guid, out DateTime started) && DateTime.UtcNow - started < CinematicLength)
                return;

            watching[activator.Guid] = DateTime.UtcNow;

            ICinematicBase cinematic = cinematicFactory.CreateCinematic<INorthernWildsShuttlesDeparture>();
            cinematic.OnEnded = player =>
            {
                watching.Remove(player.Guid);

                // the objective first (the quest is Achieved when the player gets to Algoroc), then the way to Tremor Ridge
                if (onQuest)
                    player.QuestManager.ObjectiveUpdate(ActivateControlsObjectiveId, 1u);

                player.TeleportTo(AlgorocWorldId, LandingPad.X, LandingPad.Y, LandingPad.Z);
            };

            activator.CinematicManager.QueueCinematic(cinematic);
        }
    }
}
