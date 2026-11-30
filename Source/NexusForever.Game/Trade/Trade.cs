using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Trade;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Trade;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.Game.Trade
{
    public class Trade : ITrade
    {
        // TODO: tune against authentic client value once sourced
        private const int MaxTradeSlots = 6;

        public IPlayer Initiator { get; }
        public IPlayer Target { get; }
        public TradeState State { get; private set; } = TradeState.Pending;

        private readonly List<ulong> initiatorItems = new();
        private readonly List<ulong> targetItems = new();
        private ulong initiatorCredits;
        private ulong targetCredits;
        private bool initiatorCommitted;
        private bool targetCommitted;

        public Trade(IPlayer initiator, IPlayer target)
        {
            Initiator = initiator;
            Target    = target;

            target.Session.EnqueueMessageEncrypted(new ServerP2PTradeInvite
            {
                TradeInviterUnitId = initiator.Guid
            });
        }

        public bool IsParticipant(IPlayer player)
        {
            return player == Initiator || player == Target;
        }

        public void Accept(IPlayer player)
        {
            if (State != TradeState.Pending || player != Target)
                return;

            State = TradeState.Active;
            SendResultToBoth(ServerP2PTradeResult.P2PTradeResult.PlayerAcceptedInvite, false);
        }

        public void Decline(IPlayer player)
        {
            if (State != TradeState.Pending || player != Target)
                return;

            Cancel(player, ServerP2PTradeResult.P2PTradeResult.PlayerDeclinedInvite);
        }

        public void Cancel(IPlayer player, ServerP2PTradeResult.P2PTradeResult reason)
        {
            if (State == TradeState.Finished)
                return;

            State = TradeState.Finished;

            SendResultToBoth(reason, true);

            Initiator.SetTrade(null);
            Target.SetTrade(null);
        }

        public void AddItem(IPlayer player, ulong itemGuid)
        {
            if (State != TradeState.Active || !IsParticipant(player))
                return;

            IItem item = player.Inventory.GetItem(itemGuid);
            if (item == null)
            {
                player.Session.EnqueueMessageEncrypted(new ServerP2PTradeResult
                {
                    Result    = ServerP2PTradeResult.P2PTradeResult.ErrorAddingItem,
                    Cancelled = false
                });
                return;
            }

            List<ulong> items = player == Initiator ? initiatorItems : targetItems;
            if (items.Contains(itemGuid))
                return;

            if (items.Count >= MaxTradeSlots)
            {
                player.Session.EnqueueMessageEncrypted(new ServerP2PTradeResult
                {
                    Result    = ServerP2PTradeResult.P2PTradeResult.ErrorAddingItem,
                    Cancelled = false
                });
                return;
            }

            items.Add(itemGuid);
            ResetCommits();

            var update = new ServerP2PTradeUpdateItem
            {
                TradeIndex  = (uint)(items.Count - 1),
                OwnerUnitId = player.Guid,
                Item2Id     = item.Id,
                ItemGuid    = item.Guid,
                Quantity    = item.StackCount
            };
            Initiator.Session.EnqueueMessageEncrypted(update);
            Target.Session.EnqueueMessageEncrypted(update);
        }

        public void RemoveItem(IPlayer player, ulong itemGuid)
        {
            if (State != TradeState.Active || !IsParticipant(player))
                return;

            List<ulong> items = player == Initiator ? initiatorItems : targetItems;
            if (!items.Remove(itemGuid))
                return;

            ResetCommits();

            var removed = new ServerPTPTradeItemRemoved
            {
                ItemGuid = itemGuid
            };
            Initiator.Session.EnqueueMessageEncrypted(removed);
            Target.Session.EnqueueMessageEncrypted(removed);
        }

        public void SetMoney(IPlayer player, ulong credits)
        {
            if (State != TradeState.Active || !IsParticipant(player))
                return;

            if (player == Initiator)
                initiatorCredits = credits;
            else
                targetCredits = credits;

            ResetCommits();

            var update = new ServerP2PTradeUpdateMoney
            {
                Credits = credits,
                UnitId  = player.Guid
            };
            Initiator.Session.EnqueueMessageEncrypted(update);
            Target.Session.EnqueueMessageEncrypted(update);
        }

        public void Commit(IPlayer player)
        {
            if (State != TradeState.Active || !IsParticipant(player))
                return;

            bool isInitiator = player == Initiator;
            if (isInitiator)
            {
                initiatorCommitted = !initiatorCommitted;
                SendResultToBoth(initiatorCommitted
                    ? ServerP2PTradeResult.P2PTradeResult.InitiatorCommitted
                    : ServerP2PTradeResult.P2PTradeResult.InitiatorUnCommitted, false);
            }
            else
            {
                targetCommitted = !targetCommitted;
                SendResultToBoth(targetCommitted
                    ? ServerP2PTradeResult.P2PTradeResult.TargetCommitted
                    : ServerP2PTradeResult.P2PTradeResult.TargetUnCommitted, false);
            }

            if (initiatorCommitted && targetCommitted)
                TryFinish();
        }

        public void OnParticipantRemoved(IPlayer player)
        {
            if (State == TradeState.Finished || !IsParticipant(player))
                return;

            Cancel(player, ServerP2PTradeResult.P2PTradeResult.PlayerLogOut);
        }

        private void ResetCommits()
        {
            initiatorCommitted = false;
            targetCommitted    = false;
        }

        private void TryFinish()
        {
            // matches the client UI quirk where "cancel" clears the offer then sends a commit,
            // documented on ClientP2PTradingCommit
            if (initiatorItems.Count == 0 && targetItems.Count == 0 && initiatorCredits == 0 && targetCredits == 0)
            {
                Cancel(null, ServerP2PTradeResult.P2PTradeResult.NothingToTrade);
                return;
            }

            if (!Initiator.CurrencyManager.CanAfford(CurrencyType.Credits, initiatorCredits)
                || !Target.CurrencyManager.CanAfford(CurrencyType.Credits, targetCredits)
                || initiatorItems.Any(guid => Initiator.Inventory.GetItem(guid) == null)
                || targetItems.Any(guid => Target.Inventory.GetItem(guid) == null))
            {
                Cancel(null, ServerP2PTradeResult.P2PTradeResult.ErrorInitiating);
                return;
            }

            foreach (ulong guid in initiatorItems)
            {
                IItem item = Initiator.Inventory.GetItem(guid);
                Initiator.Inventory.ItemRemove(item, ItemUpdateReason.NoReason);
                Target.Inventory.AddItem(item, InventoryLocation.Inventory, ItemUpdateReason.NoReason);
            }

            foreach (ulong guid in targetItems)
            {
                IItem item = Target.Inventory.GetItem(guid);
                Target.Inventory.ItemRemove(item, ItemUpdateReason.NoReason);
                Initiator.Inventory.AddItem(item, InventoryLocation.Inventory, ItemUpdateReason.NoReason);
            }

            if (initiatorCredits > 0)
            {
                Initiator.CurrencyManager.CurrencySubtractAmount(CurrencyType.Credits, initiatorCredits);
                Target.CurrencyManager.CurrencyAddAmount(CurrencyType.Credits, initiatorCredits);
            }

            if (targetCredits > 0)
            {
                Target.CurrencyManager.CurrencySubtractAmount(CurrencyType.Credits, targetCredits);
                Initiator.CurrencyManager.CurrencyAddAmount(CurrencyType.Credits, targetCredits);
            }

            State = TradeState.Finished;
            SendResultToBoth(ServerP2PTradeResult.P2PTradeResult.FinishedSuccess, false);

            Initiator.SetTrade(null);
            Target.SetTrade(null);
        }

        private void SendResultToBoth(ServerP2PTradeResult.P2PTradeResult result, bool cancelled)
        {
            var message = new ServerP2PTradeResult
            {
                Result    = result,
                Cancelled = cancelled
            };
            Initiator.Session.EnqueueMessageEncrypted(message);
            Target.Session.EnqueueMessageEncrypted(message);
        }
    }
}
