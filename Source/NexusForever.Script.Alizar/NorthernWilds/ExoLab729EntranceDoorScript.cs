using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared.Game;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "Northern Wilds Eldan Door" (creature 11276, "exo-lab 729 door - project 6650"), the round door at the entrance of the Exo-Lab 729: it opens when a Scientist that scanned the three
    /// control panels of the Ancient Tower (the achievement "Tower Control Panels", 3362) comes near it, and closes again after a while.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (from the client data and from the user, who stood in front of the closed door right after the scan of the three panels and expected it to open): the texts of the three
    /// panels say that each one "is part of the locking mechanism of a portal system", that "the locking mechanism is enabled, but the portal it controls is not inside the tower" and that "the cables
    /// outside the tower lead to the locked portal"; the door has no activation spell, no prerequisite and nothing in the quest tables, and no script opens a door by itself in this engine.
    /// </para>
    /// <para>
    /// TODO: not compared to retail. That the three panels are what unlocks this door (and not the puzzle of the panels of the Exo-Lab, which opens the other door, 18671, next to the datacube and the
    /// Eldan Information Construct) is a reading of the texts, the video of the Scientist missions of the zone does not show how this door is opened. The door is one entity for everyone: it opens
    /// for whoever is near it when a Scientist that did the scans is, and how long it stays open is a guess.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(11276)]
    public class ExoLab729EntranceDoorEntityScript : IDoorEntityScript, IOwnedScript<IDoorEntity>
    {
        // "Tower Control Panels"
        private const ushort AchievementId = 3362;

        private const float OpenRange = 15f;

        private static readonly TimeSpan OpenTime = TimeSpan.FromSeconds(40d);

        private IDoorEntity door;
        private UpdateTimer closeTimer;

        public void OnLoad(IDoorEntity owner)
        {
            door = owner;
            door.SetInRangeCheck(OpenRange);
        }

        public void OnEnterRange(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player || door.IsOpen)
                return;

            if (!player.AchievementManager.HasCompletedAchievement(AchievementId))
                return;

            door.OpenDoor();
        }

        public void OnOpenDoor()
        {
            closeTimer = new UpdateTimer(OpenTime);
        }

        public void OnDoorClose()
        {
            closeTimer = null;
        }

        public void Update(double lastTick)
        {
            if (closeTimer == null)
                return;

            closeTimer.Update(lastTick);
            if (!closeTimer.HasElapsed)
                return;

            closeTimer = null;
            door.CloseDoor();
        }
    }
}
