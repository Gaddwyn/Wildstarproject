using System.Linq;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// Attached to quest 3673 "Contact with Thayd". Its last objective (13391, ActivateEntity with no data, hidden, required) has no text, no marker and no creature: like the hidden
    /// finale of the Everstar Grove quests 6296 and 6302 it is completed by script, here once the visible objective, lighting the three signal flares, is done, and once the
    /// cinematic of the rescue ship ("GC004 - Contact with Thayd", <see cref="IContactWithThayd"/>) that the flares call is over.
    /// </summary>
    /// <remarks>
    /// The hidden objective makes the quest Achieved, which is what takes Sadie Brightland off the stretcher and puts the wreck of the ship on the landing zone
    /// (<see cref="SadieBrightlandEntityScript"/>, <see cref="ShipWreckEntityScript"/>), and what shows Deadeye's Datachron message "Sadie... my wife... was aboard that ship!" that
    /// completes the quest: that is for after the cinematic, as in the video of the quests of the zone (the reward screen and the message come right after the scene).
    /// </remarks>
    [ScriptFilterOwnerId(3673)]
    public class ContactWithThaydQuestScript : IQuestScript, IOwnedScript<IQuest>
    {
        private const byte LightFlaresObjectiveIndex = 0;
        private const uint HiddenObjectiveId = 13391u;

        // a player that was sent the cinematic, with when: the hidden objective only comes when it is over, so the player must not be sent it again meanwhile (the cinematic is 54 seconds long)
        private static readonly TimeSpan CinematicLength = TimeSpan.FromSeconds(90d);
        private static readonly Dictionary<uint, DateTime> watching = [];

        private readonly ICinematicFactory cinematicFactory;

        private IQuest owner;

        public ContactWithThaydQuestScript(
            ICinematicFactory cinematicFactory)
        {
            this.cinematicFactory = cinematicFactory;
        }

        public void OnLoad(IQuest owner)
        {
            this.owner = owner;
        }

        public void OnObjectiveUpdate(IQuestObjective objective)
        {
            if (objective.Index != LightFlaresObjectiveIndex)
                return;

            FlaresLit();
        }

        /// <summary>
        /// A player that lit the flares and has not seen the end of the cinematic (it was never sent, or the player left in the middle of it) is sent it again.
        /// </summary>
        public void Update(double lastTick)
        {
            FlaresLit();
        }

        private void FlaresLit()
        {
            IQuestObjective lightFlares = owner.SingleOrDefault(o => o.Index == LightFlaresObjectiveIndex);
            if (lightFlares?.IsComplete() != true)
                return;

            IQuestObjective hidden = owner.SingleOrDefault(o => o.ObjectiveInfo.Entry.Id == HiddenObjectiveId);
            if (hidden == null || hidden.IsComplete())
                return;

            IPlayer player = owner.Player;
            if (watching.TryGetValue(player.Guid, out DateTime started) && DateTime.UtcNow - started < CinematicLength)
                return;

            watching[player.Guid] = DateTime.UtcNow;

            ICinematicBase cinematic = cinematicFactory.CreateCinematic<IContactWithThayd>();
            cinematic.OnEnded = p =>
            {
                watching.Remove(p.Guid);
                p.QuestManager.ObjectiveUpdate(HiddenObjectiveId, 1u);
            };

            player.CinematicManager.QueueCinematic(cinematic);
        }
    }
}
