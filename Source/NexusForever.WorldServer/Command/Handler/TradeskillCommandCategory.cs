using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Crafting;
using NexusForever.Game.Static.RBAC;
using NexusForever.WorldServer.Command.Context;
using NexusForever.WorldServer.Command.Convert;
using NexusForever.WorldServer.Command.Static;

namespace NexusForever.WorldServer.Command.Handler
{
    [Command(Permission.Tradeskill, "A collection of commands to manage tradeskills for a character.", "tradeskill")]
    [CommandTarget(typeof(IPlayer))]
    public class TradeskillCommandCategory : CommandCategory
    {
        [Command(Permission.TradeskillLearn, "Learn a tradeskill for character.", "learn")]
        public void HandleTradeskillLearn(ICommandContext context,
            [Parameter("Tradeskill id to learn.", ParameterFlags.None, typeof(EnumParameterConverter<TradeskillType>))]
            TradeskillType tradeskill)
        {
            context.GetTargetOrInvoker<IPlayer>().TradeskillManager.Learn(tradeskill);
        }

        [Command(Permission.TradeskillDrop, "Drop a tradeskill for character.", "drop")]
        public void HandleTradeskillDrop(ICommandContext context,
            [Parameter("Tradeskill id to drop.", ParameterFlags.None, typeof(EnumParameterConverter<TradeskillType>))]
            TradeskillType tradeskill)
        {
            context.GetTargetOrInvoker<IPlayer>().TradeskillManager.Drop(tradeskill);
        }
    }
}
