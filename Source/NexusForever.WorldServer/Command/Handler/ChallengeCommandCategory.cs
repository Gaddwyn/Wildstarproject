using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.RBAC;
using NexusForever.WorldServer.Command.Context;
using NexusForever.WorldServer.Command.Static;

namespace NexusForever.WorldServer.Command.Handler
{
    [Command(Permission.Path, "A collection of commands to manage the challenges of a character.", "challenge")]
    [CommandTarget(typeof(IPlayer))]
    public class ChallengeCommandCategory : CommandCategory
    {
        [Command(Permission.PathMissionActivate, "Forget the challenges that the character completed and empty its reward tracks (points and claimed rewards), to test them again.", "reset")]
        public void HandleChallengeReset(ICommandContext context)
        {
            var player = context.GetTargetOrInvoker<IPlayer>();
            player.ChallengeManager.Reset();
            player.RewardTrackManager.Reset();

            context.SendMessage("Challenges and reward tracks reset.");
        }
    }
}
