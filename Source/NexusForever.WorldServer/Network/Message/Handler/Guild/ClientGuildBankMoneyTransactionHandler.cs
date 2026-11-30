using NexusForever.Game;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Guild;

namespace NexusForever.WorldServer.Network.Message.Handler.Guild
{
    public class ClientGuildBankMoneyTransactionHandler : IMessageHandler<IWorldSession, ClientGuildBankMoneyTransaction>
    {
        #region Dependency Injection

        private readonly IGlobalGuildManager globalGuildManager;

        public ClientGuildBankMoneyTransactionHandler(
            IGlobalGuildManager globalGuildManager)
        {
            this.globalGuildManager = globalGuildManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientGuildBankMoneyTransaction moneyTransaction)
        {
            if (globalGuildManager.GetGuild(moneyTransaction.GuildIdentity.ToGameIdentity()) is not IGuild guild)
                return;

            guild.HandleBankMoneyTransaction(session.Player, moneyTransaction.Amount);
        }
    }
}
