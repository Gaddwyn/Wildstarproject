using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Pvp;
using NexusForever.Game.Static.Pvp;
using NexusForever.Network.World.Message.Model.Pvp;
using NexusForever.Shared.Game;

namespace NexusForever.Game.Pvp
{
    public class Duel : IDuel
    {
        // TODO: tune against authentic client value once sourced
        private const double CountdownSeconds = 5d;

        public IPlayer Challenger { get; }
        public IPlayer Opponent { get; }
        public DuelState State { get; private set; } = DuelState.Pending;

        private readonly UpdateTimer countdownTimer = new(CountdownSeconds, false);

        public Duel(IPlayer challenger, IPlayer opponent)
        {
            Challenger = challenger;
            Opponent   = opponent;

            var challenge = new ServerDuelChallenge
            {
                ChallengerUnitId = challenger.Guid,
                OpponentUnitId   = opponent.Guid
            };

            // documented as "send to all observers in the nearby area", callers already validate proximity
            // between the two participants so this reaches both of them as well as any nearby onlookers
            challenger.EnqueueToVisible(challenge, true);
        }

        public bool IsParticipant(IPlayer player)
        {
            return player == Challenger || player == Opponent;
        }

        public IPlayer GetOpponentOf(IPlayer player)
        {
            if (player == Challenger)
                return Opponent;
            if (player == Opponent)
                return Challenger;
            return null;
        }

        public void Update(double lastTick)
        {
            if (State != DuelState.Countdown)
                return;

            countdownTimer.Update(lastTick);
            if (countdownTimer.HasElapsed)
                Start();
        }

        public void Accept(IPlayer player)
        {
            if (State != DuelState.Pending || player != Opponent)
                return;

            State = DuelState.Countdown;
            countdownTimer.Resume();

            var countdown = new ServerDuelCountdown
            {
                ChallengerUnitId = Challenger.Guid,
                OpponentUnitId   = Opponent.Guid
            };
            Challenger.Session.EnqueueMessageEncrypted(countdown);
            Opponent.Session.EnqueueMessageEncrypted(countdown);
        }

        public void Decline(IPlayer player)
        {
            if (State != DuelState.Pending || player != Opponent)
                return;

            Finish(Challenger, Opponent, DuelFinishReason.DeclinedRequest);
        }

        public void Forfeit(IPlayer player)
        {
            if (State is not (DuelState.Countdown or DuelState.Active) || !IsParticipant(player))
                return;

            Finish(GetOpponentOf(player), player, DuelFinishReason.Forfeited2);
        }

        public void OnParticipantDefeated(IPlayer loser)
        {
            if (State != DuelState.Active || !IsParticipant(loser))
                return;

            Finish(GetOpponentOf(loser), loser, DuelFinishReason.Defeated);
        }

        public void OnParticipantRemoved(IPlayer player)
        {
            if (State == DuelState.Finished || !IsParticipant(player))
                return;

            Finish(GetOpponentOf(player), player, DuelFinishReason.DuelCancelled);
        }

        private void Start()
        {
            State = DuelState.Active;

            var start = new ServerDuelStart
            {
                ChallengerUnitId = Challenger.Guid,
                OpponentUnitId   = Opponent.Guid
            };
            Challenger.Session.EnqueueMessageEncrypted(start);
            Opponent.Session.EnqueueMessageEncrypted(start);
        }

        private void Finish(IPlayer winner, IPlayer loser, DuelFinishReason reason)
        {
            if (State == DuelState.Finished)
                return;

            State = DuelState.Finished;

            winner.EnqueueToVisible(new ServerDuelResult
            {
                WinnerUnitId = winner.Guid,
                LoserUnitId  = loser.Guid,
                Reason       = reason
            }, true);

            Challenger.SetDuel(null);
            Opponent.SetDuel(null);
        }
    }
}
