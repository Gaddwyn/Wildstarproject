using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Game.Static.Guild;
using NexusForever.GameTable.Text.Filter;
using NexusForever.GameTable.Text.Static;
using NexusForever.Network.World.Message.Model.Guild;

namespace NexusForever.Game.Guild
{
    public partial class Guild
    {
        [GuildOperationHandler(GuildOperation.BankTabRename)]
        private IGuildResultInfo GuildOperationBankTabRename(IGuildMember member, IPlayer player, ClientGuildOperation operation)
        {
            byte tabIndex = (byte)operation.Data.UInt32Data;

            IGuildResultInfo GetResult()
            {
                if (!member.Rank.HasPermission(GuildRankPermission.BankTabRename))
                    return new GuildResultInfo(GuildResult.RankLacksRankRenamePermission, Identity);

                if (tabIndex >= Bank.TabCount)
                    return new GuildResultInfo(GuildResult.NotABankTab, Identity);

                if (!TextFilterManager.Instance.IsTextValid(operation.TextValue)
                    || !TextFilterManager.Instance.IsTextValid(operation.TextValue, UserText.GuildBankTabName))
                    return new GuildResultInfo(GuildResult.InvalidBankTabName, Identity);

                return new GuildResultInfo(GuildResult.Success, Identity);
            }

            IGuildResultInfo result = GetResult();
            if (result.Result == GuildResult.Success)
            {
                Bank.RenameTab(tabIndex, operation.TextValue);

                Broadcast(new ServerGuildBankTabRename
                {
                    GuildIdentity = Identity.ToNetworkIdentity(),
                    BankTabNames  = BuildBankTabNames()
                });
            }

            return result;
        }

        private string[] BuildBankTabNames()
        {
            var names = new string[Bank.TabCount];
            for (byte i = 0; i < names.Length; i++)
                names[i] = Bank.GetTabName(i);

            return names;
        }
    }
}
