using NexusForever.Game.Abstract.Guild;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Guild;

namespace NexusForever.WorldServer.Network.Message.Handler.Guild
{
    public class ClientGuildBankTabRenameHandler : IMessageHandler<IWorldSession, ClientGuildBankTabRename>
    {
        #region Dependency Injection

        private readonly IGlobalGuildManager globalGuildManager;

        public ClientGuildBankTabRenameHandler(
            IGlobalGuildManager globalGuildManager)
        {
            this.globalGuildManager = globalGuildManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientGuildBankTabRename tabRename)
        {
            globalGuildManager.HandleGuildOperation(session.Player, tabRename);
        }
    }
}
