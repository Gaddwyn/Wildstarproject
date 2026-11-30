using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Guild;
using NexusForever.Network.World.Message.Model.Guild;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.Game.Guild
{
    public partial class Guild
    {
        /// <summary>
        /// Send the contents of the supplied bank tab to <paramref name="player"/>.
        /// </summary>
        public void SendBankTabInventory(IPlayer player, byte tabIndex)
        {
            if (tabIndex >= Bank.TabCount)
                return;

            player.Session.EnqueueMessageEncrypted(new ServerGuildBankTabInventory
            {
                GuildIdentity  = Identity.ToNetworkIdentity(),
                BankTabIndex   = (InventoryLocation)(100 + tabIndex),
                InventoryItems = Bank.GetTabItems(tabIndex)
                    .Select(i => new InventoryItem
                    {
                        Item   = i.Build(),
                        Reason = ItemUpdateReason.NoReason
                    })
                    .ToList()
            });
        }

        /// <summary>
        /// Handle a deposit (negative amount) or withdrawal (positive amount) of guild bank money.
        /// </summary>
        public void HandleBankMoneyTransaction(IPlayer player, long amount)
        {
            IGuildMember member = GetMember(player.CharacterId);
            if (member == null || amount == 0)
                return;

            if (amount < 0)
            {
                ulong depositAmount = (ulong)(-amount);
                if (!player.CurrencyManager.CanAfford(CurrencyType.Credits, depositAmount))
                    return;

                player.CurrencyManager.CurrencySubtractAmount(CurrencyType.Credits, depositAmount);
                Bank.DepositMoney(depositAmount);

                BroadcastBankMoney();
            }
            else
            {
                ulong withdrawAmount = (ulong)amount;
                if (member.BankMoneyWithdrawnToday + withdrawAmount > member.Rank.BankMoneyWithdrawlLimits)
                {
                    SendGuildResult(player.Session, GuildResult.ExceededMoneyWithdrawLimitToday, Identity);
                    return;
                }

                if (!Bank.TryWithdrawMoney(withdrawAmount))
                {
                    SendGuildResult(player.Session, GuildResult.InsufficientMoneyInGuild, Identity);
                    return;
                }

                member.RecordBankMoneyWithdrawal(withdrawAmount);

                player.CurrencyManager.CurrencyAddAmount(CurrencyType.Credits, withdrawAmount, true);

                player.Session.EnqueueMessageEncrypted(new ServerGuildBankWithdraw
                {
                    GuildIdentity  = Identity.ToNetworkIdentity(),
                    WithdrawlInfo  = member.BuildWithdrawlInfo()
                });

                BroadcastBankMoney();
            }
        }

        /// <summary>
        /// Broadcast the current guild bank balance to the guild.
        /// </summary>
        /// <remarks>
        /// TODO: Influence/WarCoins aren't tracked by <see cref="IGuild"/> yet, sent as 0 until implemented.
        /// </remarks>
        private void BroadcastBankMoney()
        {
            Broadcast(new ServerGuildInfluenceAndMoney
            {
                GuildIdentity           = Identity.ToNetworkIdentity(),
                Influence               = 0,
                BonusInfluenceRemaining = 0,
                CashAmount              = Bank.Money,
                WarCoins                = 0
            });
        }

        /// <summary>
        /// Handle a transfer of a single item between a player's inventory and this guild's bank (in either direction),
        /// or a reorganisation between two bank tabs.
        /// </summary>
        /// <remarks>
        /// TODO: only whole-stack transfers are supported, the client's partial stack Count is otherwise ignored.
        /// </remarks>
        public void HandleBankItemTransaction(IPlayer player, ulong sourceItemGuid, ItemLocation source, ItemLocation destination, bool useFirstFreeSlot = false)
        {
            IGuildMember member = GetMember(player.CharacterId);
            if (member == null)
                return;

            bool sourceIsBank = IsGuildBankLocation(source.Location);
            bool destIsBank   = IsGuildBankLocation(destination.Location);

            if (sourceIsBank == destIsBank && !sourceIsBank)
                return;

            if (!sourceIsBank && destIsBank)
                DepositItem(player, source, GetTabIndex(destination.Location), destination.BagIndex, useFirstFreeSlot);
            else if (sourceIsBank && !destIsBank)
                WithdrawItem(player, member, sourceItemGuid, GetTabIndex(source.Location));
            else
                MoveWithinBank(player, member, sourceItemGuid, GetTabIndex(source.Location), GetTabIndex(destination.Location), destination.BagIndex, useFirstFreeSlot);
        }

        private void DepositItem(IPlayer player, ItemLocation source, byte destinationTab, uint destinationBagIndex, bool useFirstFreeSlot)
        {
            if (destinationTab >= Bank.TabCount)
                return;

            if (useFirstFreeSlot)
            {
                uint? freeIndex = Bank.GetFirstFreeBagIndex(destinationTab);
                if (freeIndex == null)
                    return;

                destinationBagIndex = freeIndex.Value;
            }

            IItem item = player.Inventory.ItemDelete(source, ItemUpdateReason.NoReason);
            if (item == null)
                return;

            IGuildBankItem bankItem = Bank.AddItem(destinationTab, destinationBagIndex, item.Id, item.StackCount, item.Charges, item.Durability);

            Broadcast(new ServerGuildBankInventoryAdd
            {
                GuildIdentity = Identity.ToNetworkIdentity(),
                InventoryItem = new InventoryItem
                {
                    Item   = bankItem.Build(),
                    Reason = ItemUpdateReason.NoReason
                }
            });
        }

        private void WithdrawItem(IPlayer player, IGuildMember member, ulong sourceItemGuid, byte sourceTab)
        {
            if (sourceTab >= Bank.TabCount)
                return;

            if ((member.Rank.BankPermissions & (1ul << sourceTab)) == 0)
                return;

            IGuildBankItem item = Bank.GetItem(sourceItemGuid);
            if (item == null || item.TabIndex != sourceTab)
                return;

            Bank.RemoveItem(item);

            player.Inventory.ItemCreate(InventoryLocation.Inventory, item.ItemId, item.StackCount, ItemUpdateReason.NoReason, item.Charges);

            member.RecordBankTabWithdrawal(sourceTab);

            Broadcast(new ServerGuildBankInventoryRemove
            {
                GuildIdentity = Identity.ToNetworkIdentity(),
                ItemGuid      = sourceItemGuid
            });

            player.Session.EnqueueMessageEncrypted(new ServerGuildBankWithdraw
            {
                GuildIdentity = Identity.ToNetworkIdentity(),
                WithdrawlInfo = member.BuildWithdrawlInfo()
            });
        }

        private void MoveWithinBank(IPlayer player, IGuildMember member, ulong sourceItemGuid, byte sourceTab, byte destinationTab, uint destinationBagIndex, bool useFirstFreeSlot)
        {
            if (sourceTab >= Bank.TabCount || destinationTab >= Bank.TabCount)
                return;

            if ((member.Rank.BankPermissions & (1ul << sourceTab)) == 0)
                return;

            IGuildBankItem item = Bank.GetItem(sourceItemGuid);
            if (item == null || item.TabIndex != sourceTab)
                return;

            if (useFirstFreeSlot)
            {
                uint? freeIndex = Bank.GetFirstFreeBagIndex(destinationTab);
                if (freeIndex == null)
                    return;

                destinationBagIndex = freeIndex.Value;
            }

            Bank.RemoveItem(item);
            IGuildBankItem movedItem = Bank.AddItem(destinationTab, destinationBagIndex, item.ItemId, item.StackCount, item.Charges, item.Durability);

            Broadcast(new ServerGuildBankInventoryRemove
            {
                GuildIdentity = Identity.ToNetworkIdentity(),
                ItemGuid      = sourceItemGuid
            });

            Broadcast(new ServerGuildBankInventoryAdd
            {
                GuildIdentity = Identity.ToNetworkIdentity(),
                InventoryItem = new InventoryItem
                {
                    Item   = movedItem.Build(),
                    Reason = ItemUpdateReason.NoReason
                }
            });
        }

        private static bool IsGuildBankLocation(InventoryLocation location)
        {
            return location is >= InventoryLocation.GuildBankTab1 and <= InventoryLocation.GuildBankTab10;
        }

        private static byte GetTabIndex(InventoryLocation location)
        {
            return (byte)(location - InventoryLocation.GuildBankTab1);
        }
    }
}
