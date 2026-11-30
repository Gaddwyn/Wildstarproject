using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Movement;
using NexusForever.Game.Abstract.Entity.Movement.AntiTamper;
using NexusForever.Game.Abstract.Entity.Movement.Command;
using NexusForever.Game.Abstract.Entity.Movement.Command.Mode;
using NexusForever.Game.Abstract.Entity.Movement.Command.Move;
using NexusForever.Game.Abstract.Entity.Movement.Command.Platform;
using NexusForever.Game.Abstract.Entity.Movement.Command.Position;
using NexusForever.Game.Abstract.Entity.Movement.Command.Rotation;
using NexusForever.Game.Abstract.Entity.Movement.Command.Scale;
using NexusForever.Game.Abstract.Entity.Movement.Command.State;
using NexusForever.Game.Abstract.Entity.Movement.Command.Time;
using NexusForever.Game.Abstract.Entity.Movement.Command.Velocity;
using NexusForever.Game.Abstract.Entity.Movement.Generator;
using NexusForever.Game.Entity.Movement.Generator;
using NexusForever.Game.Static.Combat.CrowdControl;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Entity.Movement.Command.Mode;
using NexusForever.Game.Static.Entity.Movement.Command.State;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.Game.Static.Spell.Proc;
using NexusForever.Network.Session;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Entity.Command;
using NexusForever.Network.World.Message.Model;
using NexusForever.Shared;

namespace NexusForever.Game.Entity.Movement
{
    public class MovementManager : IMovementManager
    {
        /// <summary>
        /// Owner <see cref="IWorldEntity"/> for the <see cref="IMovementManager"/>.
        /// </summary>
        public IWorldEntity Owner { get; private set; }

        /// <summary>
        /// Determines if one or more groups have been modified and need to be sent to the client.
        /// </summary>
        public bool IsDirty { get; set; }

        /// <summary>
        /// Determines if an entity command requires resynchronisation after loading.
        /// </summary>
        public bool RequiresSynchronisation => timeCommandGroup.RequiresSynchronisation
            || platformCommandGroup.RequiresSynchronisation
            || positionCommandGroup.RequiresSynchronisation
            || velocityCommandGroup.RequiresSynchronisation
            || moveCommandGroup.RequiresSynchronisation
            || rotationCommandGroup.RequiresSynchronisation
            || scaleCommandGroup.RequiresSynchronisation
            || stateCommandGroup.RequiresSynchronisation
            || modeCommandGroup.RequiresSynchronisation;

        /// <summary>
        /// Determins if the <see cref="IWorldEntity"/> owner is being controlled by the server.
        /// </summary>
        /// <remarks>
        /// This can be false if a player is controlling the entity.
        /// </remarks>
        public bool ServerControl
        {
            get => serverControl;
            set
            {
                serverControl = value;

                if (!serverControl)
                    Finalise();
            }
        }

        private bool serverControl = true;

        private static readonly NLog.ILogger log = NLog.LogManager.GetCurrentClassLogger();

        // the places where this entity stood on the ground, for the entities that are controlled by the client
        private GroundTrail groundTrail;

        #region Dependency Injection

        private readonly ITimeCommandGroup timeCommandGroup;
        private readonly IPlatformCommandGroup platformCommandGroup;

        private readonly IPositionCommandGroup positionCommandGroup;
        private readonly IVelocityCommandGroup velocityCommandGroup;
        private readonly IMoveCommandGroup moveCommandGroup;
        private readonly IRotationCommandGroup rotationCommandGroup;
        private readonly IScaleCommandGroup scaleCommandGroup;
        private readonly IStateCommandGroup stateCommandGroup;
        private readonly IModeCommandGroup modeCommandGroup;

        private readonly IClientMovementCommandValidator commandValidator;

        public MovementManager(
            ITimeCommandGroup timeCommandGroup,
            IPlatformCommandGroup platformCommandGroup,
            IPositionCommandGroup positionCommandGroup,
            IVelocityCommandGroup velocityCommandGroup,
            IMoveCommandGroup moveCommandGroup,
            IRotationCommandGroup rotationCommandGroup,
            IScaleCommandGroup scaleCommandGroup,
            IStateCommandGroup stateCommandGroup,
            IModeCommandGroup modeCommandGroup,
            IClientMovementCommandValidator commandValidator)
        {
            this.timeCommandGroup     = timeCommandGroup;
            this.platformCommandGroup = platformCommandGroup;
            this.positionCommandGroup = positionCommandGroup;
            this.velocityCommandGroup = velocityCommandGroup;
            this.moveCommandGroup     = moveCommandGroup;
            this.rotationCommandGroup = rotationCommandGroup;
            this.scaleCommandGroup    = scaleCommandGroup;
            this.stateCommandGroup    = stateCommandGroup;
            this.modeCommandGroup     = modeCommandGroup;

            this.commandValidator     = commandValidator;
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="IMovementManager"/> with owner <see cref="IWorldEntity"/>.
        /// </summary>
        public void Initialise(IWorldEntity entity)
        {
            Owner = entity;

            timeCommandGroup.Initialise();
            platformCommandGroup.Initialise();
            positionCommandGroup.Initialise(this);
            velocityCommandGroup.Initialise(this);
            moveCommandGroup.Initialise(this);
            rotationCommandGroup.Initialise(this, positionCommandGroup);
            scaleCommandGroup.Initialise(this);
            stateCommandGroup.Initialise(this);
            modeCommandGroup.Initialise(this);
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            if (Owner.Map == null)
                return;

            timeCommandGroup.Update(lastTick);
            platformCommandGroup.Update(lastTick);
            positionCommandGroup.Update(lastTick);
            velocityCommandGroup.Update(lastTick);
            moveCommandGroup.Update(lastTick);
            rotationCommandGroup.Update(lastTick);
            scaleCommandGroup.Update(lastTick);
            stateCommandGroup.Update(lastTick);
            modeCommandGroup.Update(lastTick);

            BroadcastNetworkEntityCommands();
        }

        /// <summary>
        /// Return the default entity commands if schronisation is required.
        /// </summary>
        /// <remarks>
        /// The true entity commands will be send to the client after loading.
        /// </remarks>
        public IEnumerable<INetworkEntityCommand> GetInitialNetworkEntityCommands()
        {
            var commands = new List<INetworkEntityCommand>
            {
                platformCommandGroup.GetDefaultNetworkEntityCommand(),
                positionCommandGroup.GetDefaultNetworkEntityCommand(),
                velocityCommandGroup.GetDefaultNetworkEntityCommand(),
                moveCommandGroup.GetDefaultNetworkEntityCommand(),
                rotationCommandGroup.GetDefaultNetworkEntityCommand(),
                scaleCommandGroup.GetDefaultNetworkEntityCommand(),
                stateCommandGroup.GetDefaultNetworkEntityCommand(),
                modeCommandGroup.GetDefaultNetworkEntityCommand()
            };

            return commands;
        }

        /// <summary>
        /// Return the current entity commands.
        /// </summary>
        public IEnumerable<INetworkEntityCommand> GetNetworkEntityCommands()
        {
            static void AddNetworkEntityCommand(List<INetworkEntityCommand> commands, INetworkEntityCommand command)
            {
                if (command != null)
                    commands.Add(command);
            }

            var commands = new List<INetworkEntityCommand>();
            //AddNetworkEntityCommand(commands, timeCommandGroup.GetNetworkEntityCommand());
            AddNetworkEntityCommand(commands, platformCommandGroup.GetNetworkEntityCommand());
            AddNetworkEntityCommand(commands, positionCommandGroup.GetNetworkEntityCommand());
            AddNetworkEntityCommand(commands, velocityCommandGroup.GetNetworkEntityCommand());
            AddNetworkEntityCommand(commands, moveCommandGroup.GetNetworkEntityCommand());
            AddNetworkEntityCommand(commands, rotationCommandGroup.GetNetworkEntityCommand());
            AddNetworkEntityCommand(commands, scaleCommandGroup.GetNetworkEntityCommand());
            AddNetworkEntityCommand(commands, stateCommandGroup.GetNetworkEntityCommand());
            AddNetworkEntityCommand(commands, modeCommandGroup.GetNetworkEntityCommand());

            return commands;
        }

        private ServerEntityCommand BuildNetworkEntityCommands()
        {
            var serverEntityCommand = new ServerEntityCommand
            {
                Guid             = Owner.Guid,
                Time             = GetTime(),
                TimeReset        = timeCommandGroup.TimeReset,
                ServerControlled = ServerControl,
                Commands         = GetNetworkEntityCommands().ToList()
            };

            return serverEntityCommand;
        }

        /// <summary>
        /// Send current entity commands to supplied <see cref="IGameSession"/>.
        /// </summary>
        public void SendNetworkEntityCommands(IGameSession session)
        {
            session.EnqueueMessageEncrypted(BuildNetworkEntityCommands());
        }

        /// <summary>
        /// Broadcast current entitycommands if changes have occured since the last broadcast.
        /// </summary>
        public void BroadcastNetworkEntityCommands()
        {
            void EntityCommandGroupRequiresBroadcast(IEntityCommandGroup commandGroup)
            {
                if (commandGroup.IsDirty)
                {
                    commandGroup.IsDirty = false;
                    IsDirty = true;
                }
            }

            EntityCommandGroupRequiresBroadcast(timeCommandGroup);
            EntityCommandGroupRequiresBroadcast(platformCommandGroup);
            EntityCommandGroupRequiresBroadcast(positionCommandGroup);
            EntityCommandGroupRequiresBroadcast(velocityCommandGroup);
            EntityCommandGroupRequiresBroadcast(moveCommandGroup);
            EntityCommandGroupRequiresBroadcast(rotationCommandGroup);
            EntityCommandGroupRequiresBroadcast(scaleCommandGroup);
            EntityCommandGroupRequiresBroadcast(stateCommandGroup);
            EntityCommandGroupRequiresBroadcast(modeCommandGroup);

            if (!IsDirty)
                return;

            // only send commands to self if server controlled
            Owner.EnqueueToVisible(BuildNetworkEntityCommands(), ServerControl);

            IsDirty                    = false;
            timeCommandGroup.TimeReset = false;
        }

        /// <summary>
        /// Process incoming entity commands from client.
        /// </summary>
        public void HandleClientEntityCommands(IEnumerable<INetworkEntityCommand> commands, uint time)
        {
            if (ServerControl)
                return;

            // Stun is the only CC state confirmed live to need this - a stunned player was still able to move.
            // Only position-changing commands are skipped; rotation/state/mode etc. still apply normally.
            bool isStunned = Owner is IUnitEntity unitEntity && unitEntity.HasCCState(CCState.Stun);

            foreach (INetworkEntityCommand command in commands)
            {
                switch (command.Model)
                {
                    case SetTimeCommand setTime:
                        commandValidator.ValidateTime(setTime.Time, GetTime());
                        break;
                    case SetPositionCommand setPosition:
                    {
                        if (isStunned)
                            break;

                        commandValidator.ValidatePosition();
                        SetPosition(setPosition.Position, setPosition.Blend);

                        // where the entity is on the ground, a creature that chases it ends on the same ground
                        if ((GetState() & (StateFlags.Jump | StateFlags.DoubleJump | StateFlags.Fall)) == 0)
                        {
                            groundTrail ??= new GroundTrail();
                            groundTrail.Add(setPosition.Position);
                        }

                        break;
                    }
                    case SetVelocityCommand setVelocity:
                        if (isStunned)
                            break;

                        SetVelocity(setVelocity.Velocity, setVelocity.Blend);
                        break;
                    case SetMoveCommand setMove:
                        if (isStunned)
                            break;

                        SetMove(setMove.Move, setMove.Blend);
                        break;
                    case SetRotationCommand setRotation:
                        SetRotation(setRotation.Rotation, setRotation.Blend);
                        break;
                    case SetStateCommand setState:
                    {
                        commandValidator.ValidateState();
                        SetState(setState.State);
                        break;
                    }
                    case SetModeCommand setMode:
                    {
                        commandValidator.ValidateMode();
                        SetMode(setMode.Mode);
                        break;
                    }
                    case SetPlatformCommand setPlatform:
                        SetPlatform(setPlatform.UnitId != 0u ? setPlatform.UnitId : null);
                        break;
                    default:
                        break;
                }
            }
        }

        /// <summary>
        /// Finalise the current entity command for each group.
        /// </summary>
        public void Finalise()
        {
            timeCommandGroup.Finalise();
            platformCommandGroup.Finalise();
            // finalise rotation before position to ensure the correct rotation is used for the position
            rotationCommandGroup.Finalise();
            positionCommandGroup.Finalise();
            velocityCommandGroup.Finalise();
            moveCommandGroup.Finalise();
            scaleCommandGroup.Finalise();
            stateCommandGroup.Finalise();
            modeCommandGroup.Finalise();
        }

        /// <summary>
        /// Return the current server time.
        /// </summary>
        public uint GetTime()
        {
            return timeCommandGroup.GetTime();
        }
        
        /// <summary>
        /// Reset the current server time to 0.
        /// </summary>
        /// <remarks>
        /// This will reset the time synchronisation information at the client.
        /// </remarks>
        public void ResetTime()
        {
            timeCommandGroup.ResetTime();
            IsDirty = true;
        }

        /// <summary>
        /// Return current platform unit id.
        /// </summary>
        public uint? GetPlatform()
        {
            return platformCommandGroup.GetPlatform();
        }

        /// <summary>
        /// Set platform with supplied unit id.
        /// </summary>
        public void SetPlatform(uint? platformUnitId)
        {
            platformCommandGroup.SetPlatform(platformUnitId);
        }

        /// <summary>
        /// Return the current position.
        /// </summary>
        public Vector3 GetPosition()
        {
            return positionCommandGroup.GetPosition();
        }

        /// <summary>
        /// Set position with the supplied <see cref="Vector3"/>.
        /// </summary>
        /// <remarks>
        /// Be aware that this position doesn't always match the grid position (eg: when on a platform/vehicle)
        /// </remarks>
        public void SetPosition(Vector3 position, bool blend)
        {
            positionCommandGroup.SetPosition(position, blend);
        }

        /// <summary>
        /// Set position with the supplied <see cref="Vector3"/> key and time values.
        /// </summary>
        public void SetPositionKeys(List<uint> times, List<Vector3> positions)
        {
            positionCommandGroup.SetPositionKeys(times, positions, KeyReturnControlCallback());
            KeyRemoveControl();
        }

        private Action KeyReturnControlCallback()
        {
            Action callback = null;
            if (!ServerControl && Owner is IPlayer player)
                callback = () => player.SetControl(player);

            return callback;
        }

        private void KeyRemoveControl()
        {
            if (!ServerControl && Owner is IPlayer player)
                player.SetControl(null);
        }

        /// <summary>
        /// Launch a new custom spline with supplied nodes, <see cref="SplineType"/>, <see cref="SplineMode"/> and speed.
        /// </summary>
        public void SetPositionPath(List<Vector3> nodes, SplineType type, SplineMode mode, float speed)
        {
            if (!ServerControl)
                return;

            // ensure first and last nodes aren't the same
            if (nodes[0] == nodes[^1])
                return;

            positionCommandGroup.SetPositionPath(nodes, type, mode, speed);
        }

        /// <summary>
        /// Launch a new single spline with supplied <see cref="SplineMode"/> and speed.
        /// </summary>
        public void SetPositionSpline(ushort splineId, SplineMode mode, float speed)
        {
            if (!ServerControl)
                return;

            positionCommandGroup.SetPositionSpline(splineId, mode, speed);
        }

        /// <summary>
        /// Launch a new multi spline with supplied <see cref="SplineMode"/> and speed.
        /// </summary>
        public void SetPositionMultiSpline(List<ushort> splineIds, SplineMode mode, float speed)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Launch a new projectile with the supplied flight time, gravity and position.
        /// </summary>
        public void SetPositionProjectile(uint flightTime, float gravity, Vector3 position)
        {
            if (!ServerControl)
                return;

            SetModeDefault();
            SetStateDefault();
            SetVelocityDefaults();
            //SetMove(Vector3.Zero, false);

            positionCommandGroup.SetPositionProjectile(flightTime, gravity, position);
        }

        public bool HasVelocity
        {
            get => hasVelocity;
            set
            {
                if (hasVelocity != value && Owner is IUnitEntity unit)
                {
                    if (value == true)
                        unit.ProcManager.TriggerProc(ProcType.BeginMoving);
                    else
                        unit.ProcManager.TriggerProc(ProcType.StopsMoving);
                }

                hasVelocity = value;
            }
        }

        private bool hasVelocity;

        /// <summary>
        /// Return the current velocity.
        /// </summary>
        public Vector3 GetVelocity()
        {
            return velocityCommandGroup.GetVelocity();
        }

        /// <summary>
        /// Set velocity with the supplied <see cref="Vector3"/>.
        /// </summary>
        public void SetVelocity(Vector3 velocity, bool blend)
        {
            velocityCommandGroup.SetVelocity(velocity, blend);
            HasVelocity = velocity.Length() > 0;
        }

        /// <summary>
        /// Set velocity with the supplied <see cref="Vector3"/> key and time values.
        /// </summary>
        public void SetVelocityKeys(List<uint> times, List<Vector3> velocities)
        {
            if (!ServerControl)
                return;

            velocityCommandGroup.SetVelocityKeys(times, velocities);
        }

        /// <summary>
        /// Set velocity with the default values.
        /// </summary>
        public void SetVelocityDefaults()
        {
            if (!ServerControl)
                return;

            velocityCommandGroup.SetVelocityDefaults();
        }

        /// <summary>
        /// Return the current move direction.
        /// </summary>
        public Vector3 GetMove()
        {
            return moveCommandGroup.GetMove();
        }

        /// <summary>
        /// Set move direction with the supplied <see cref="Vector3"/>.
        /// </summary>
        public void SetMove(Vector3 move, bool blend)
        {
            moveCommandGroup.SetMove(move, blend);
        }

        /// <summary>
        /// Set move direction with the supplied <see cref="Vector3"/> key and time values.
        /// </summary>
        public void SetMoveKeys(List<uint> times, List<Vector3> moves)
        {
            if (!ServerControl)
                return;

            moveCommandGroup.SetMoveKeys(times, moves);
        }

        /// <summary>
        /// Set move direction with the default values.
        /// </summary>
        public void SetMoveDefaults(bool blend)
        {
            if (!ServerControl)
                return;

            moveCommandGroup.SetMoveDefaults(blend);
        }

        /// <summary>
        /// Return the current rotation.
        /// </summary>
        public Vector3 GetRotation()
        {
            return rotationCommandGroup.GetRotation();
        }

        /// <summary>
        /// Set rotation with the supplied rotation <see cref="Vector3"/>.
        /// </summary>
        /// <remarks>
        /// Be aware that this rotation doesn't always match the entity rotation (eg: when on a vehicle)
        /// </remarks>
        public void SetRotation(Vector3 rotation, bool blend)
        {
            rotationCommandGroup.SetRotation(rotation, blend);
        }

        /// <summary>
        /// Set rotation with the supplied <see cref="Vector3"/> key and time values.
        /// </summary>
        public void SetRotationKeys(List<uint> times, List<Vector3> rotations)
        {
            rotationCommandGroup.SetRotationKeys(times, rotations, KeyReturnControlCallback());
            KeyRemoveControl();
        }

        /// <summary>
        /// Set rotation to follow the rotation of the nodes of the supplied spline with <see cref="SplineMode"/> and speed.
        /// </summary>
        public void SetRotationSpline(ushort splineId, SplineMode mode, float speed)
        {
            if (!ServerControl)
                return;

            rotationCommandGroup.SetRotationSpline(splineId, mode, speed);
        }

        /// <summary>
        /// NYI
        /// </summary>
        public void SetRotationMultiSpline()
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Set rotation to face the supplied unit id.
        /// </summary>
        public void SetRotationFaceUnit(uint faceUnit)
        {
            if (!ServerControl)
                return;

            rotationCommandGroup.SetRotationFaceUnit(faceUnit);
        }

        /// <summary>
        /// Set rotation to face the supplied <see cref="Vector3"/> position.
        /// </summary>
        public void SetRotationFacePosition(Vector3 position)
        {
            if (!ServerControl)
                return;

            rotationCommandGroup.SetRotationFacePosition(position);
        }

        /// <summary>
        /// Set the rotation value to the supplied spin.
        /// </summary>
        /// <remarks>
        /// <paramref name="rotation"/> is the initial rotation value.
        /// <paramref name="spin"/> is the amount of radians to spin per second.
        /// </remarks>
        public void SetRotationSpin(Vector3 rotation, TimeSpan duration, float spin)
        {
            if (!ServerControl)
                return;

            rotationCommandGroup.SetRotationSpin(rotation, duration, spin);
        }

        /// <summary>
        /// Set rotation with the default values.
        /// </summary>
        /// <remarks>
        /// Rotation will be the direction of movement of paths, splines or keys.
        /// </remarks>
        public void SetRotationDefaults()
        {
            if (!ServerControl)
                return;

            rotationCommandGroup.SetRotationDefaults();
        }

        /// <summary>
        /// Return the current scale.
        /// </summary>
        public float GetScale()
        {
            return scaleCommandGroup.GetScale();
        }

        /// <summary>
        /// Set scale with the supplied value.
        /// </summary>
        public void SetScale(float scale)
        {
            if (!ServerControl)
                return;

            scaleCommandGroup.SetScale(scale);
        }

        /// <summary>
        /// Set scale with the supplied value key and time values.
        /// </summary>
        public void SetScaleKeys(List<uint> times, List<float> scales)
        {
            if (!ServerControl)
                return;

            scaleCommandGroup.SetScaleKeys(times, scales);
        }

        /// <summary>
        /// Reurn the current <see cref="StateFlags"/>.
        /// </summary>
        public StateFlags GetState()
        {
            return stateCommandGroup.GetState();
        }

        /// <summary>
        /// Set the state flags with the supplied <see cref="StateFlags"/>.
        /// </summary>
        public void SetState(StateFlags state)
        {
            stateCommandGroup.SetState(state);
        }

        /// <summary>
        /// Set the state flags with the supplied <see cref="StateFlags"/> key and time values.
        /// </summary>
        public void SetStateKeys(List<uint> times, List<StateFlags> states)
        {
            if (!ServerControl)
                return;

            stateCommandGroup.SetStateKeys(times, states);
        }

        /// <summary>
        /// Set the <see cref="StateFlags"/> with the default values.
        /// </summary>
        public void SetStateDefault()
        {
            if (!ServerControl)
                return;

            stateCommandGroup.SetStateDefault();
        }

        /// <summary>
        /// Return the current <see cref="ModeType"/>.
        /// </summary>
        public ModeType GetMode()
        {
            return modeCommandGroup.GetMode();
        }

        /// <summary>
        /// Set the <see cref="ModeType"/>.
        /// </summary>
        public void SetMode(ModeType mode)
        {
            modeCommandGroup.SetMode(mode);
        }

        /// <summary>
        /// Set the <see cref="ModeType"/> with the supplied <see cref="ModeType"/> key and time values.
        /// </summary>
        public void SetModeKeys(List<uint> times, List<ModeType> modes)
        {
            if (!ServerControl)
                return;

            modeCommandGroup.SetModeKeys(times, modes);
        }

        /// <summary>
        /// Set the <see cref="ModeType"/> with the default values.
        /// </summary>
        public void SetModeDefault()
        {
            if (!ServerControl)
                return;

            modeCommandGroup.SetModeDefault();
        }

        /// <summary>
        /// Return the height of the ground where this entity, controlled by the client, stood a short while ago within the supplied horizontal distance of the supplied point.
        /// </summary>
        public bool TryGetGroundHeight(float x, float z, float radius, out float height)
        {
            if (groundTrail != null)
                return groundTrail.TryGetHeight(x, z, radius, out height);

            height = 0f;
            return false;
        }

        /// <summary>
        /// Launch a new chase spline, chasing the supplied <see cref="IWorldEntity"/> at distance.
        /// </summary>
        public void Chase(IWorldEntity entity, float distance)
        {
            if (!ServerControl)
                return;

            SetState(StateFlags.Move);
            SetMoveDefaults(false);
            SetRotationFaceUnit(entity.Guid);

            Vector3 start       = positionCommandGroup.GetPosition();
            Vector3 destination = entity.Position.GetPoint2D(GetRotation().X, distance);

            // the destination is not at the height of the target: it jumps, falls and is knocked up, and a creature that follows it into the air stays there
            bool targetOnTerrain = ChaseGround.OnTerrain(Owner.Map, entity.Position);
            float? ground = entity.MovementManager.TryGetGroundHeight(destination.X, destination.Z, ChaseGround.GroundSampleRadius, out float groundHeight) ? groundHeight : null;
            destination.Y = ChaseGround.Height(Owner.Map, start, destination, entity.Position.Y, IsInAir(entity), targetOnTerrain, ground);

            // a straight line between the two ends hangs over a slope that is not straight (found with the user: a monster flew over a slope while it chased): the path goes along
            // the terrain every 2 units where the map has some, and rises or falls evenly to the destination where it has not
            var generator = new DirectMovementGenerator
            {
                Begin                = start,
                Final                = destination,
                Map                  = Owner.Map,
                StopAtLedge          = true,
                DestinationOnTerrain = targetOnTerrain
            };

            List<Vector3> nodes = generator.CalculatePath();

            // heights of the chase, to find where a creature that stays in the air gets them from (see ChaseGround)
            log.Trace($"Chase by {Owner.Guid} (creature {(Owner as IWorldEntity)?.CreatureId}) of {entity.Guid}: start {start}, target {entity.Position} (on terrain {targetOnTerrain}, in air {IsInAir(entity)}), destination {destination}, " +
                $"terrain at the destination {Owner.Map?.GetTerrainHeight(destination.X, destination.Z)}, ground sample {ground}, {nodes.Count} nodes, last {(nodes.Count > 0 ? nodes[^1].ToString() : "none")}.");

            // already at the edge of a ledge over the target: it stays there
            if (!IsPath(nodes))
                return;

            float speed = Owner.GetPropertyValue(Property.MoveSpeedMultiplier) * 8f;
            LaunchSpline(nodes, SplineType.Linear, SplineMode.OneShot, speed);
        }

        /// <summary>
        /// Launch a new spline with the supplied nodes, <see cref="SplineType"/>, <see cref="SplineMode"/> and speed.
        /// </summary>
        public void LaunchSpline(List<Vector3> nodes, SplineType type, SplineMode mode, float speed)
        {
            if (!ServerControl)
                return;

            SetState(StateFlags.Move);
            SetMoveDefaults(false);
            SetRotationDefaults();

            SetPositionPath(nodes, type, mode, speed);
        }

        /// <summary>
        /// Launch a new linear spline from where the entity is to the supplied destination, along the terrain of the map every 2 units (the height goes evenly from the start to the
        /// destination where the map has no terrain) instead of in a straight line over whatever is between them.
        /// </summary>
        public void LaunchPathTo(Vector3 destination, float speed)
        {
            if (!ServerControl)
                return;

            var generator = new DirectMovementGenerator
            {
                Begin = positionCommandGroup.GetPosition(),
                Final = destination,
                Map   = Owner.Map
            };

            LaunchSpline(generator.CalculatePath(), SplineType.Linear, SplineMode.OneShot, speed);
        }

        /// <summary>
        /// Return whether the supplied nodes make a path that can be launched: a spline needs two nodes that are not on the same point.
        /// </summary>
        private static bool IsPath(List<Vector3> nodes)
        {
            return nodes.Count >= 2 && Vector3.Distance(nodes[0], nodes[^1]) > 0.01f;
        }

        /// <summary>
        /// Launch a new spline with the supplied spline id, <see cref="SplineMode"/> and speed.
        /// </summary>
        /// <remarks>
        /// Specify <paramref name="rotation"/> to use the rotation values in the tbl.
        /// </remarks>
        public void LaunchSpline(ushort splineId, SplineMode mode, float speed, bool rotation)
        {
            if (!ServerControl)
                return;

            SetState(StateFlags.Move);
            SetMoveDefaults(false);

            // the rotation of the nodes of the spline, or the direction of movement
            if (rotation)
                SetRotationSpline(splineId, mode, speed);
            else
                SetRotationDefaults();

            SetPositionSpline(splineId, mode, speed);
        }

        /// <summary>
        /// Launch a new custom linear spline where the points are generated by <see cref="IMovementGenerator"/>.
        /// </summary>
        public void LaunchGenerator(IMovementGenerator generator, float speed, SplineMode mode = SplineMode.OneShot)
        {
            if (!ServerControl)
                return;

            List<Vector3> nodes = generator.CalculatePath();
            LaunchSpline(nodes, SplineType.Linear, mode, speed);
        }

        /// <summary>
        /// Return whether the supplied <see cref="IWorldEntity"/> is jumping, double jumping or falling.
        /// </summary>
        private static bool IsInAir(IWorldEntity entity)
        {
            return (entity.MovementManager.GetState() & (StateFlags.Jump | StateFlags.DoubleJump | StateFlags.Fall)) != 0;
        }

        /// <summary>
        /// Launch a new follow spline, following the supplied <see cref="IWorldEntity"/> at distance.
        /// </summary>
        public void Follow(IWorldEntity entity, float distance)
        {
            if (!ServerControl)
                return;

            SetState(StateFlags.Move);
            SetMoveDefaults(false);
            SetRotationFaceUnit(entity.Guid);

            // angle is directly behind entity being followed
            float angle = -entity.Rotation.X;
            angle += MathF.PI / 2;

            Vector3 begin = positionCommandGroup.GetPosition();
            Vector3 final = entity.Position.GetPoint2D(angle, distance);
            float? ground = entity.MovementManager.TryGetGroundHeight(final.X, final.Z, ChaseGround.GroundSampleRadius, out float groundHeight) ? groundHeight : null;
            final.Y = ChaseGround.Height(entity.Map, begin, final, entity.Position.Y, IsInAir(entity), false, ground);

            var generator = new DirectMovementGenerator
            {
                Begin = begin,
                Final = final,
                Map   = entity.Map
            };

            // TODO: calculate speed based on entity being followed.
            List<Vector3> nodes = generator.CalculatePath();
            SetPositionPath(nodes, SplineType.Linear, SplineMode.OneShot, 8f);
        }

    }
}
