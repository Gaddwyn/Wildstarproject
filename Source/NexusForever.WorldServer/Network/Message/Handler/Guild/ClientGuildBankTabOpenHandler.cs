using NexusForever.Game;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Guild;

namespace NexusForever.WorldServer.Network.Message.Handler.Guild
{
    public class ClientGuildBankTabOpenHandler : IMessageHandler<IWorldSession, ClientGuildBankTabOpen>
    {
        #region Dependency Injection

        private readonly IGlobalGuildManager globalGuildManager;

        public ClientGuildBankTabOpenHandler(
            IGlobalGuildManager globalGuildManager)
        {
            this.globalGuildManager = globalGuildManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientGuildBankTabOpen tabOpen)
        {
            if (globalGuildManager.GetGuild(tabOpen.GuildIdentity.ToGameIdentity()) is not IGuild guild)
                return;

            guild.SendBankTabInventory(session.Player, (byte)(tabOpen.BankTabIndex - 100));
        }
    }
}
