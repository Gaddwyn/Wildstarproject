using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Cinematic;

namespace NexusForever.Game.Abstract.Cinematic
{
    public interface ICinematicBase
    {
        ushort CinematicId { get; set; }
        uint Duration { get; set; }
        CinematicFlags InitialFlags { get; set; }
        CancelType InitialCancelMode { get; set; }
        Dictionary<uint, IActor> Actors { get; }
        Dictionary<uint, uint> Texts { get; }
        List<IKeyframeAction> Keyframes { get; }
        List<ICamera> Cameras { get; }
        ITransition StartTransition { get; }
        ITransition EndTransition { get; }

        /// <summary>
        /// Invoked, with the player it was played to, when the client reports that the cinematic has ended (it played to the end or was skipped).
        /// </summary>
        Action<IPlayer> OnEnded { get; set; }

        /// <summary>
        /// Starts Playback for this <see cref="ICinematicBase"/>, sending the packets to the Player.
        /// </summary>
        void StartPlayback(IPlayer player);
    }
}
