using System.Linq;
using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Movement;
using NexusForever.Game.Static.Entity;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Entity.Model;
using NexusForever.Game.Abstract.Entity.Creature;

namespace NexusForever.Game.Entity
{
    /// <summary>
    /// A server-driven flying shuttle used by the taxi fast-travel system - nobody ever sits in the
    /// <see cref="VehicleSeatType.Pilot"/> seat, the passenger's WASD input (if any arrives) has no effect on it.
    /// </summary>
    /// <remarks>
    /// Movement is driven manually here (a straight-line <see cref="Vector3.Lerp"/> each tick, via the plain
    /// <see cref="Relocate"/> used by any grid entity) instead of <see cref="Movement.MovementManager.LaunchSpline"/>.
    /// <see cref="IPlayer.SetControl"/> is required for the client to visually attach its camera/avatar to the
    /// vehicle at all (confirmed live: without it, server-side position/relocate/zone-crossing all worked
    /// correctly and the passenger boarded fine, but nothing was rendered moving, and the player could still
    /// freely self-move with WASD while the server tracked them elsewhere). But <see cref="IPlayer.SetControl"/>
    /// also sets this entity's <see cref="ControllerGuid"/>, which flips <see cref="Movement.MovementManager.ServerControl"/>
    /// to false on THIS vehicle - and nearly every <see cref="Movement.MovementManager"/> method (including
    /// <see cref="Movement.MovementManager.LaunchSpline(List{Vector3}, Static.Entity.Movement.Spline.SplineType, Static.Entity.Movement.Spline.SplineMode, float)"/>)
    /// silently no-ops while that's false, since it means "the client drives this entity's movement now" (correct
    /// for a player-piloted mount, wrong for an autonomous shuttle). Confirmed live: with a spline-based approach
    /// the vehicle froze in place immediately after boarding once <see cref="IPlayer.SetControl"/> ran. Driving
    /// position manually sidesteps <see cref="Movement.MovementManager.ServerControl"/> entirely, so both can
    /// coexist: the client sees itself as attached to the vehicle, and the vehicle still moves under it.
    /// </remarks>
    public class TaxiVehicleEntity : VehicleEntity, ITaxiEntity
    {
        // no TaxiRouteEntry field carries a flight speed/duration - first-pass reasoned constant, not
        // verified against real client behaviour, adjust after testing in game
        private const float FlightSpeed = 100f;

        // EntityType.Taxi (9) sends an identical network payload to EntityType.Mount (7, see MountEntityModel -
        // byte-for-byte the same Write() as TaxiEntityModel) but confirmed live: nothing about the vehicle or
        // the passenger ever rendered as EntityType.Taxi, despite every message being sent correctly
        // (ServerEntityCreate, ServerVehiclePassengerAdd, ServerMovementControl) and the server-side flight/
        // relocate/dismount all verified working - client-side handling of EntityType.Taxi specifically may be
        // incomplete in this build. Reporting as EntityType.Mount instead as a test; NumberPilots stays 0 on
        // the underlying UnitVehicleEntry so this still can't be piloted
        public override EntityType Type => EntityType.Mount;

        public bool IsFlying => flying;

        private Vector3 origin;
        private Vector3 destination;
        private float flightDuration;
        private float flightElapsed;
        private bool flying;

        #region Dependency Injection

        public TaxiVehicleEntity(
            IMovementManager movementManager,
            IEntitySummonFactory entitySummonFactory)
            : base(movementManager, entitySummonFactory)
        {
        }

        #endregion

        public void Initialise(ICreatureInfo creatureInfo, uint vehicleId, Vector3 position, Vector3 rotation)
        {
            Initialise(creatureInfo, vehicleId, position, rotation, position);
        }

        /// <summary>
        /// Initialise a server-driven taxi shuttle at the supplied position/rotation, flying towards
        /// <paramref name="destination"/> once added to the map.
        /// </summary>
        public void Initialise(ICreatureInfo creatureInfo, uint vehicleId, Vector3 position, Vector3 rotation, Vector3 destination)
        {
            Initialise(creatureInfo, vehicleId, 0u);

            Position         = position;
            Rotation         = rotation;
            origin           = position;
            this.destination = destination;

            // a zero-length flight (destination == spawn position, eg. same-node request) would never finish
            // travelling, stranding the passenger - covered by HandleEffectRapidTransport not summoning a
            // vehicle at all for that case, but guard here too
            float distance = Vector3.Distance(origin, destination);
            if (distance >= 0.1f)
            {
                flightDuration = distance / FlightSpeed;
                flying         = true;
            }
        }

        public override void Update(double lastTick)
        {
            base.Update(lastTick);

            if (!flying)
                return;

            flightElapsed += (float)lastTick;
            if (flightElapsed >= flightDuration)
            {
                flying = false;
                RelocateOnMap(destination);

                foreach (IVehiclePassenger passenger in this.ToList())
                {
                    IPlayer player = GetVisible<IPlayer>(passenger.Guid);
                    player?.Dismount();
                }
                return;
            }

            RelocateOnMap(Vector3.Lerp(origin, destination, flightElapsed / flightDuration));
        }

        protected override void OnPassengerAdd(IPlayer player, VehicleSeatType seatType, byte seatPosition)
        {
            player.SetControl(this);
        }

        protected override void OnPassengerRemove(IPlayer player, VehicleSeatType seatType, byte seatPosition)
        {
            player.SetControl(player);
        }

        protected override IEntityModel BuildEntityModel()
        {
            return new MountEntityModel
            {
                CreatureId    = CreatureInfo.Entry.Id,
                UnitVehicleId = (ushort)VehicleEntry.Id,
                OwnerId       = 0u, // no confirmed semantics for a server-driven shuttle with no owning player
                Passengers    = passengers
                    .Select(p => new Network.World.Message.Model.Shared.VehiclePassenger
                    {
                        SeatType     = p.SeatType,
                        SeatPosition = p.SeatPosition,
                        UnitId       = p.Guid
                    })
                    .ToList()
            };
        }
    }
}
