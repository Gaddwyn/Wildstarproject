using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Network.Session;
using NexusForever.Network.World.Message.Model.Cinematic;

namespace NexusForever.Game.Cinematic
{
    /// <summary>
    /// Puts a FullScreenEffect (a table of the client: the blind, the snare, the hologram...) over the screen of the player for a while during a cinematic.
    /// </summary>
    public class FullScreenEffectKeyframe : IKeyframeAction
    {
        public uint Delay { get; }
        public uint FullScreenEffectId { get; }
        public uint Duration { get; }

        public FullScreenEffectKeyframe(uint delay, uint fullScreenEffectId, uint duration)
        {
            Delay              = delay;
            FullScreenEffectId = fullScreenEffectId;
            Duration           = duration;
        }

        public void Send(IGameSession session)
        {
            session.EnqueueMessageEncrypted(new ServerCinematicFullScreenEffectAdd
            {
                Delay              = Delay,
                FullScreenEffectId = FullScreenEffectId
            });

            if (Duration > 0u)
            {
                session.EnqueueMessageEncrypted(new ServerCinematicFullScreenEffectRemove
                {
                    Delay              = Delay + Duration,
                    FullScreenEffectId = FullScreenEffectId
                });
            }
        }
    }
}
