using NexusForever.Game;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Guild;

namespace NexusForever.WorldServer.Network.Message.Handler.Guild
{
    public class ClientGuildBankTransaction2Handler : IMessageHandler<IWorldSession, ClientGuildBankTransaction2>
    {
        #region Dependency Injection

        private readonly IGlobalGuildManager globalGuildManager;

        public ClientGuildBankTransaction2Handler(
            IGlobalGuildManager globalGuildManager)
        {
            this.globalGuildManager = globalGuildManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientGuildBankTransaction2 transaction)
        {
            if (globalGuildManager.GetGuild(transaction.GuildIdentity.ToGameIdentity()) is not IGuild guild)
                return;

            guild.HandleBankItemTransaction(session.Player, transaction.SourceItemGuid, transaction.Source, transaction.Destination, transaction.UseFirstFreeSlot);
        }
    }
}
