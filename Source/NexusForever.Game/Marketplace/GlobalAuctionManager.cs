using Microsoft.Extensions.Logging;
using NexusForever.Database;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Marketplace;
using NexusForever.Game.Character;
using NexusForever.Game.Entity;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Item;
using NexusForever.Game.Static.Marketplace;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Marketplace;
using NexusForever.Network.World.Message.Model.Marketplace.Filter;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Network.World.Message.Static;
using NexusForever.Shared;
using NexusForever.Shared.Game;

namespace NexusForever.Game.Marketplace
{
    public class GlobalAuctionManager : Singleton<GlobalAuctionManager>, IGlobalAuctionManager
    {
        // real WildStar auction duration data wasn't available to source this against - 48h is a reasonable,
        // commonly used MMO auction house default and is easy to retune here if better data turns up
        private static readonly TimeSpan AuctionDuration = TimeSpan.FromHours(48d);

        private readonly ILogger<GlobalAuctionManager> log;

        private readonly Dictionary<ulong, IAuction> auctions = new();
        private readonly UpdateTimer expiryTimer = new(30d);

        public GlobalAuctionManager(
            ILogger<GlobalAuctionManager> log)
        {
            this.log = log;
        }

        public void Initialise()
        {
            foreach (CharacterAuctionModel model in DatabaseManager.Instance.GetDatabase<CharacterDatabase>().GetAuctions())
            {
                var auction = new Auction(model);
                auctions.Add(auction.Id, auction);
            }

            log.LogInformation($"Loaded {auctions.Count} active auctions.");
        }

        public void Update(double lastTick)
        {
            expiryTimer.Update(lastTick);
            if (!expiryTimer.HasElapsed)
                return;

            expiryTimer.Reset();

            DateTime now = DateTime.UtcNow;
            List<IAuction> expired = auctions.Values.Where(a => a.ExpirationTime <= now).ToList();
            foreach (IAuction auction in expired)
                SettleExpiredAuction(auction);
        }

        public (GenericError Result, IAuction Auction) CreateAuction(IPlayer seller, ulong itemGuid, ulong minimumBid, ulong buyoutPrice)
        {
            IItem item = seller.Inventory.GetItem(itemGuid);
            if (item == null)
                return (GenericError.AuctionCannotFillOrder, null);

            if (item.Location == InventoryLocation.Equipped)
                return (GenericError.AuctionCannotFillOrder, null);

            if (buyoutPrice > 0ul && minimumBid > buyoutPrice)
                return (GenericError.AuctionOrderTooBig, null);

            var itemLocation = new ItemLocation
            {
                Location = item.Location,
                BagIndex = item.BagIndex
            };
            IItem removed = seller.Inventory.ItemDelete(itemLocation, ItemUpdateReason.NoReason);

            var auction = new Auction(AssetManager.Instance.NextAuctionId, seller.CharacterId, removed.Id, removed.StackCount,
                removed.Charges, removed.Durability, minimumBid, buyoutPrice, AuctionDuration);

            auctions.Add(auction.Id, auction);
            DatabaseManager.Instance.GetDatabase<CharacterDatabase>().Save(auction).FireAndForgetAsync();

            log.LogTrace($"Character {seller.CharacterId} listed auction {auction.Id} (item {auction.ItemId} x{auction.StackCount}).");

            return (GenericError.Ok, auction);
        }

        public (GenericError Result, IAuction Auction) PlaceBid(IPlayer bidder, ulong auctionId, ulong amount)
        {
            if (!auctions.TryGetValue(auctionId, out IAuction auction) || auction.PendingDelete)
                return (GenericError.AuctionNotFound, null);

            if (auction.SellerCharacterId == bidder.CharacterId)
                return (GenericError.AuctionOwnItem, auction);

            bool isBuyout = auction.IsBuyout(amount);
            if (isBuyout)
            {
                // always charge exactly the listed buyout price, regardless of what the client sent
                amount = auction.BuyoutPrice;
            }
            else
            {
                ulong minimumNextBid = auction.CurrentBid > 0ul ? auction.CurrentBid + 1ul : auction.MinimumBid;
                if (amount < minimumNextBid)
                    return (GenericError.AuctionBidTooLow, auction);

                if (auction.BuyoutPrice > 0ul && amount >= auction.BuyoutPrice)
                    return (GenericError.AuctionBidTooHigh, auction);
            }

            if (!bidder.CurrencyManager.CanAfford(CurrencyType.Credits, amount))
                return (GenericError.AuctionCannotFillOrder, auction);

            // escrow the new bid immediately, refund whoever we're outbidding
            bidder.CurrencyManager.CurrencySubtractAmount(CurrencyType.Credits, amount);

            if (auction.TopBidderCharacterId != 0ul)
            {
                SendSystemMail(auction.TopBidderCharacterId, 0u, 0u,
                    $"Outbid: {GetItemName(auction.ItemId)}", $"You were outbid on your auction for {GetItemName(auction.ItemId)}. Your bid has been refunded.",
                    auction.CurrentBid, null);
            }

            auction.PlaceBid(bidder.CharacterId, amount);
            DatabaseManager.Instance.GetDatabase<CharacterDatabase>().Save(auction).FireAndForgetAsync();

            if (isBuyout)
                SettleWonAuction(auction);

            return (GenericError.Ok, auction);
        }

        public (GenericError Result, IAuction Auction) CancelAuction(IPlayer seller, ulong auctionId)
        {
            if (!auctions.TryGetValue(auctionId, out IAuction auction) || auction.PendingDelete)
                return (GenericError.AuctionNotFound, null);

            if (auction.SellerCharacterId != seller.CharacterId)
                return (GenericError.AuctionOwnItem, auction);

            if (auction.TopBidderCharacterId != 0ul)
                return (GenericError.AuctionAlreadyHasBid, auction);

            RemoveAuction(auction);

            SendSystemMail(auction.SellerCharacterId, auction.ItemId, auction.StackCount,
                $"Auction Cancelled: {GetItemName(auction.ItemId)}", "Your auction was cancelled and the item has been returned to you.",
                0ul, auction);

            return (GenericError.Ok, auction);
        }

        public List<IAuction> GetOwnedAuctions(ulong characterId)
        {
            return auctions.Values.Where(a => a.SellerCharacterId == characterId).ToList();
        }

        public (List<IAuction> Results, uint TotalCount) Search(List<uint> item2FamilyIds, uint item2CategoryId, uint item2TypeId,
            List<uint> item2Ids, List<IAuctionFilter> filters, AuctionSort sort, bool reverseSort, uint page, uint pageSize = 50u)
        {
            IEnumerable<IAuction> query = auctions.Values;

            if (item2Ids is { Count: > 0 })
                query = query.Where(a => item2Ids.Contains(a.ItemId));
            else
            {
                if (item2FamilyIds is { Count: > 0 })
                    query = query.Where(a => item2FamilyIds.Contains(ItemManager.Instance.GetItemInfo(a.ItemId)?.FamilyEntry?.Id ?? 0u));
                if (item2CategoryId > 0u)
                    query = query.Where(a => ItemManager.Instance.GetItemInfo(a.ItemId)?.CategoryEntry?.Id == item2CategoryId);
                if (item2TypeId > 0u)
                    query = query.Where(a => ItemManager.Instance.GetItemInfo(a.ItemId)?.TypeEntry?.Id == item2TypeId);
            }

            foreach (IAuctionFilter filter in filters)
                query = ApplyFilter(query, filter);

            query = sort switch
            {
                AuctionSort.MinBid => query.OrderBy(a => a.MinimumBid),
                AuctionSort.Buyout => query.OrderBy(a => a.BuyoutPrice),
                AuctionSort.TimeLeft => query.OrderBy(a => a.ExpirationTime),
                _ => query.OrderBy(a => a.Id)
            };

            List<IAuction> results = (reverseSort ? query.Reverse() : query).ToList();
            uint total = (uint)results.Count;

            List<IAuction> page_ = results
                .Skip((int)(page * pageSize))
                .Take((int)pageSize)
                .ToList();

            return (page_, total);
        }

        private IEnumerable<IAuction> ApplyFilter(IEnumerable<IAuction> query, IAuctionFilter filter)
        {
            switch (filter)
            {
                case LevelAuctionFilter level:
                    return query.Where(a =>
                    {
                        Item2Entry entry = ItemManager.Instance.GetItemInfo(a.ItemId)?.Entry;
                        return entry != null && entry.RequiredLevel >= level.Minimum && entry.RequiredLevel <= level.Maximum;
                    });
                case QualityAuctionFilter quality:
                    return query.Where(a =>
                    {
                        Item2Entry entry = ItemManager.Instance.GetItemInfo(a.ItemId)?.Entry;
                        return entry != null && (Quality)entry.ItemQualityId >= quality.Minimum && (Quality)entry.ItemQualityId <= quality.Maximum;
                    });
                case BuyoutMaxAuctionFilter buyoutMax:
                    return query.Where(a => a.BuyoutPrice > 0ul && a.BuyoutPrice <= buyoutMax.BuyoutPrice);
                default:
                    // PropertyMin/PropertyMax/RuneSlot/EquippableBy require deeper item-property introspection
                    // this codebase doesn't currently expose - accept them (so the request doesn't error out)
                    // without actually narrowing results, rather than fabricate matching logic
                    log.LogTrace($"Auction filter {filter.GetType().Name} accepted but not enforced.");
                    return query;
            }
        }

        private void SettleExpiredAuction(IAuction auction)
        {
            RemoveAuction(auction);

            if (auction.TopBidderCharacterId == 0ul)
            {
                // no bids - return the item to the seller unsold
                SendSystemMail(auction.SellerCharacterId, auction.ItemId, auction.StackCount,
                    $"Auction Expired: {GetItemName(auction.ItemId)}", "Your auction expired with no bids and the item has been returned to you.",
                    0ul, auction);

                log.LogTrace($"Auction {auction.Id} expired unsold, returned to seller {auction.SellerCharacterId}.");
            }
            else
            {
                SettleWonAuctionCore(auction);
                log.LogTrace($"Auction {auction.Id} expired with a winning bid, settled to {auction.TopBidderCharacterId}.");
            }
        }

        private void SettleWonAuction(IAuction auction)
        {
            RemoveAuction(auction);
            SettleWonAuctionCore(auction);
        }

        private void SettleWonAuctionCore(IAuction auction)
        {
            SendSystemMail(auction.TopBidderCharacterId, auction.ItemId, auction.StackCount,
                $"Auction Won: {GetItemName(auction.ItemId)}", "You won this auction.",
                0ul, auction);

            SendSystemMail(auction.SellerCharacterId, 0u, 0u,
                $"Auction Sold: {GetItemName(auction.ItemId)}", "Your auction has sold.",
                auction.CurrentBid, null);
        }

        private void RemoveAuction(IAuction auction)
        {
            auctions.Remove(auction.Id);
            auction.EnqueueDelete(true);
            DatabaseManager.Instance.GetDatabase<CharacterDatabase>().Save(auction).FireAndForgetAsync();
        }

        /// <summary>
        /// Deliver an item and/or currency to a character via mail, written directly to the database rather
        /// than through a live <see cref="IPlayer"/>'s mail manager, since auction settlement (outbid refunds,
        /// sales, expiry) must work identically whether the recipient is online or not.
        /// </summary>
        private void SendSystemMail(ulong recipientCharacterId, uint itemId, uint stackCount, string subject, string body,
            ulong currencyAmount, IAuction itemSource)
        {
            DatabaseManager.Instance.GetDatabase<CharacterDatabase>().Save(context =>
            {
                ulong mailId = AssetManager.Instance.NextMailId;

                context.Add(new CharacterMailModel
                {
                    Id             = mailId,
                    RecipientId    = recipientCharacterId,
                    SenderType     = (byte)Game.Static.Mail.SenderType.Creature,
                    Subject        = subject,
                    Message        = body,
                    CurrencyType   = (byte)CurrencyType.Credits,
                    CurrencyAmount = currencyAmount,
                    DeliveryTime   = (byte)Game.Static.Mail.DeliverySpeed.Instant,
                    CreateTime     = DateTime.UtcNow
                });

                if (itemId != 0u && stackCount != 0u)
                {
                    var itemModel = new ItemModel
                    {
                        Id         = ItemManager.Instance.NextItemId,
                        ItemId     = itemId,
                        StackCount = stackCount,
                        Charges    = itemSource?.Charges ?? 0u,
                        Durability = itemSource?.Durability ?? 0f,
                        OwnerId    = null,
                        Location   = (ushort)InventoryLocation.Inventory,
                    };
                    context.Add(itemModel);

                    context.Add(new CharacterMailAttachmentModel
                    {
                        Id       = mailId,
                        Index    = 0u,
                        ItemGuid = itemModel.Id
                    });
                }
            }).FireAndForgetAsync();
        }

        private static string GetItemName(uint itemId)
        {
            IItemInfo info = ItemManager.Instance.GetItemInfo(itemId);
            if (info?.Entry == null)
                return "Unknown Item";

            return GameTableManager.Instance.TextEnglish.GetEntry(info.Entry.LocalizedTextIdName) ?? "Unknown Item";
        }
    }
}
