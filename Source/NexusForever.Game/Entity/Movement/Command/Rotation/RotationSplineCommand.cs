using System.Numerics;
using NexusForever.Game.Abstract.Entity.Movement.Command.Position;
using NexusForever.Game.Abstract.Entity.Movement.Command.Rotation;
using NexusForever.Game.Static.Entity.Movement.Command;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Entity.Command;

namespace NexusForever.Game.Entity.Movement.Command.Rotation
{
    /// <summary>
    /// The rotation of an entity follows the rotation of the nodes of a Spline2 (the facing quaternion of each node), as in
    /// <see cref="PositionSplineCommand"/> the position follows their positions.
    /// </summary>
    /// <remarks>
    /// Used with the same spline as the position: the client plays both by itself. Where the rotation is on the spline (<c>Position</c>) is where the position spline is, read from the
    /// position command when it is the same kind of command (an entity that comes into view in the middle of the flight).
    /// </remarks>
    public class RotationSplineCommand : IRotationCommand
    {
        public EntityCommand Command => EntityCommand.SetRotationSpline;

        /// <summary>
        /// Returns if the command has been finalised.
        /// </summary>
        public bool IsFinalised => false;

        private ushort splineId;
        private SplineMode mode;
        private float speed;
        private Vector3 rotation;
        private IPositionCommandGroup group;

        /// <summary>
        /// Initialise command with the spline, <see cref="SplineMode"/>, speed, the rotation to keep when the position is not a spline and the position <see cref="IPositionCommandGroup"/>.
        /// </summary>
        public void Initialise(ushort splineId, SplineMode mode, float speed, Vector3 rotation, IPositionCommandGroup group)
        {
            this.splineId = splineId;
            this.mode     = mode;
            this.speed    = speed;
            this.rotation = rotation;
            this.group    = group;
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            // deliberately empty
        }

        /// <summary>
        /// Returns the <see cref="INetworkEntityCommand"/> for the entity command.
        /// </summary>
        public INetworkEntityCommand GetNetworkEntityCommand()
        {
            float position = 0f;
            if (group.Command.Command == EntityCommand.SetPositionSpline
                && group.Command.GetNetworkEntityCommand().Model is SetPositionSplineCommand positionModel)
                position = positionModel.Position;

            return new NetworkEntityCommand
            {
                Command = Command,
                Model   = new SetRotationSplineCommand
                {
                    SplineId            = splineId,
                    Speed               = (ushort)MathF.Round(speed),
                    Position            = position,
                    Mode                = (byte)mode,
                    Offset              = 0u,
                    Blend               = false,
                    AdjustSpeedToLength = true
                }
            };
        }

        /// <summary>
        /// Returns the current <see cref="Vector3"/> rotation for the entity command.
        /// </summary>
        public Vector3 GetRotation()
        {
            IPositionCommand command = group.Command;
            if (command.Command is EntityCommand.SetPositionSpline
                or EntityCommand.SetPositionPath
                or EntityCommand.SetPositionKeys)
                return command.GetRotation();

            return rotation;
        }
    }
}
