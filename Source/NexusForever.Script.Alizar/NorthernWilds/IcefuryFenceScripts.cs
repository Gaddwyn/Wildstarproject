using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared.Game;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "Barrier Control Panel" (12653, "Barrier Control Panel - Objective - Q3487", "Deactivating Fence"): activating it takes down the laser fence of Camp Icefury, which keeps the player out of the
    /// landing pads (the Dominion shuttles and the ships' controls) until the Dominion are beaten; the fence is the "Icefury Fence Door" (16799), the door that this panel opens.
    /// </summary>
    /// <remarks>
    /// TODO: not compared to retail. Found with the user, who activated the panel ("quand j'interagis avec le panneau des barrières elle ne se désactive pas"): the activation spell is the generic
    /// one (1817, 2 seconds) and nothing opened the door. The video of the quests of the zone ("Ep. 03 - Arrival in Algoroc") says that the panel takes down the fence ("yep so no more fence"). That
    /// the door is the one fence that this panel controls and that it opens for everyone are guesses; that it comes back up after 30 seconds is the user's memory of the retail game.
    /// </remarks>
    [ScriptFilterCreatureId(12653)]
    public class BarrierControlPanelEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // "Icefury Fence Door - Door - W917"
        private const uint FenceDoorCreatureId = 16799;

        public void OnLoad(IWorldEntity owner)
        {
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            foreach (IDoorEntity door in activator.GetVisibleCreature<IDoorEntity>(FenceDoorCreatureId).ToList())
            {
                if (!door.IsOpen)
                    door.OpenDoor();
            }
        }
    }

    /// <summary>
    /// The "Icefury Fence Door" (16799): the section of the laser fence that the Barrier Control Panel (<see cref="BarrierControlPanelEntityScript"/>) takes down; it comes back up after a while.
    /// </summary>
    [ScriptFilterCreatureId(16799)]
    public class IcefuryFenceDoorEntityScript : IDoorEntityScript, IOwnedScript<IDoorEntity>
    {
        private static readonly TimeSpan OpenTime = TimeSpan.FromSeconds(30d);

        private IDoorEntity door;
        private UpdateTimer closeTimer;

        public void OnLoad(IDoorEntity owner)
        {
            door = owner;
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
