using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Network.Session;
using NexusForever.Network.World.Message.Model.Cinematic;

namespace NexusForever.Game.Cinematic
{
    /// <summary>
    /// Points the camera (<see cref="ServerCinematicCameraRotation"/>): the yaw turns around the vertical axis, 0 looks towards -Z (checked in game
    /// within about 20 degrees only), and a positive pitch looks DOWN (checked in game: with the pitch of a camera looking up the camera looked down).
    /// </summary>
    public class CameraRotation : IKeyframeAction
    {
        public uint Delay { get; }
        public float Yaw { get; }
        public float Pitch { get; }

        public CameraRotation(uint delay, float yaw, float pitch)
        {
            Delay = delay;
            Yaw   = yaw;
            Pitch = pitch;
        }

        public void Send(IGameSession session)
        {
            session.EnqueueMessageEncrypted(new ServerCinematicCameraRotation
            {
                Delay = Delay,
                Yaw   = Yaw,
                Pitch = Pitch
            });
        }
    }
}
