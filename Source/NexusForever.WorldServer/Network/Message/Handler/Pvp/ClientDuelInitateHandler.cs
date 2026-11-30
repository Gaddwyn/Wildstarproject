using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Pvp;
using NexusForever.Game.Static.Pvp;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Pvp;

namespace NexusForever.WorldServer.Network.Message.Handler.Pvp
{
    public class ClientDuelInitateHandler : IMessageHandler<IWorldSession, ClientDuelInitate>
    {
        // TODO: tune against authentic client value once sourced
        private const float MaxDuelDistance = 15f;

        public void HandleMessage(IWorldSession session, ClientDuelInitate _)
        {
            IPlayer challenger = session.Player;

            IPlayer opponent = challenger.TargetGuid.HasValue
                ? challenger.GetVisible<IPlayer>(challenger.TargetGuid.Value)
                : null;

            DuelFailureReason? failure = Validate(challenger, opponent);
            if (failure.HasValue)
            {
                challenger.Session.EnqueueMessageEncrypted(new ServerDuelFailure
                {
                    Reason = failure.Value
                });
                return;
            }

            var duel = new Duel(challenger, opponent);
            challenger.SetDuel(duel);
            opponent.SetDuel(duel);
        }

        private static DuelFailureReason? Validate(IPlayer challenger, IPlayer opponent)
        {
            if (opponent == null || opponent == challenger)
                return DuelFailureReason.InvalidDuelTarget;

            if (!challenger.IsAlive)
                return DuelFailureReason.YouCannotDuelWhileDead;
            if (!opponent.IsAlive)
                return DuelFailureReason.CannotDuelDeadPlayer;

            if (challenger.Duel != null)
                return challenger.Duel.State == DuelState.Active
                    ? DuelFailureReason.YouAreAlreadyDueling
                    : DuelFailureReason.YouHaveDuelRequestPending;

            if (opponent.Duel != null)
                return opponent.Duel.State == DuelState.Active
                    ? DuelFailureReason.PlayerIsAlreadyDueling
                    : DuelFailureReason.PlayerHasDuelRequestPending;

            if (opponent.IgnoreDuelRequests)
                return DuelFailureReason.PlayerIsIgnoringDuels;

            if (challenger.InCombat)
                return DuelFailureReason.YouAreInCombat;
            if (opponent.InCombat)
                return DuelFailureReason.PlayerIsInCombat;

            if (Vector3.Distance(challenger.Position, opponent.Position) > MaxDuelDistance)
                return DuelFailureReason.TooFarAway;

            return null;
        }
    }
}
