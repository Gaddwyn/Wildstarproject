using System.Numerics;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Network.Session;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Message.Model.Cinematic;

namespace NexusForever.Game.Cinematic
{
    /// <summary>
    /// Puts the camera at a fixed place of the world (<see cref="ServerCinematicCameraPosVel"/>), instead of on a Spline2 path, or, with
    /// <see cref="Target"/>, the point that it looks at (what the flag means is a guess, to be checked in game).
    /// </summary>
    public class CameraPosition : IKeyframeAction
    {
        public uint Delay { get; }
        public Vector3 Position { get; }
        public Vector3 Velocity { get; }
        public bool Target { get; }

        public CameraPosition(uint delay, Vector3 position, Vector3 velocity = default, bool target = false)
        {
            Delay    = delay;
            Position = position;
            Velocity = velocity;
            Target   = target;
        }

        public void Send(IGameSession session)
        {
            session.EnqueueMessageEncrypted(new ServerCinematicCameraPosVel
            {
                Delay    = Delay,
                Position = new Position(Position),
                Velocity = Velocity,
                Target   = Target
            });
        }
    }
}
