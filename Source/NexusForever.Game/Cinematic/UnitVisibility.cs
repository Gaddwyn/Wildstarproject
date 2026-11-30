using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Network.Session;
using NexusForever.Network.World.Message.Model.Cinematic;

namespace NexusForever.Game.Cinematic
{
    /// <summary>
    /// Shows or hides a unit of the world (by its guid) during a cinematic. Every cinematic starts by hiding all the units (<see cref="ActorVisibility"/>
    /// of unit 0 is sent with the player actor), which includes the player's own character.
    /// </summary>
    public class UnitVisibility : IKeyframeAction
    {
        public uint Delay { get; }
        public uint UnitId { get; }
        public bool Hide { get; }

        public UnitVisibility(uint delay, uint unitId, bool hide)
        {
            Delay  = delay;
            UnitId = unitId;
            Hide   = hide;
        }

        public void Send(IGameSession session)
        {
            session.EnqueueMessageEncrypted(new ServerCinematicActorVisibility
            {
                Delay  = Delay,
                UnitId = UnitId,
                Hide   = Hide
            });
        }
    }
}
