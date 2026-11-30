using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Marketplace;
using NexusForever.Network.World.Message.Model.Marketplace;

namespace NexusForever.Game.Marketplace
{
    public class Auction : IAuction
    {
        [Flags]
        public enum AuctionSaveMask
        {
            None   = 0x0000,
            Create = 0x0001,
            Delete = 0x0002,
            Bid    = 0x0004
        }

        public ulong Id { get; }
        public ulong SellerCharacterId { get; }
        public uint ItemId { get; }
        public uint StackCount { get; }
        public uint Charges { get; }
        public float Durability { get; }
        public ulong MinimumBid { get; }
        public ulong BuyoutPrice { get; }
        public DateTime CreateTime { get; }
        public DateTime ExpirationTime { get; }

        public ulong CurrentBid { get; private set; }
        public ulong TopBidderCharacterId { get; private set; }

        public bool PendingCreate => (saveMask & AuctionSaveMask.Create) != 0;
        public bool PendingDelete => (saveMask & AuctionSaveMask.Delete) != 0;

        private AuctionSaveMask saveMask;

        /// <summary>
        /// Create a new <see cref="IAuction"/> from an existing database model.
        /// </summary>
        public Auction(CharacterAuctionModel model)
        {
            Id                    = model.Id;
            SellerCharacterId     = model.CharacterId;
            ItemId                = model.ItemId;
            StackCount            = model.StackCount;
            Charges               = model.Charges;
            Durability            = model.Durability;
            MinimumBid            = model.MinimumBid;
            BuyoutPrice           = model.BuyoutPrice;
            CurrentBid            = model.CurrentBid;
            TopBidderCharacterId  = model.TopBidderCharacterId;
            CreateTime            = model.CreateTime;
            ExpirationTime        = model.ExpirationTime;

            saveMask = AuctionSaveMask.None;
        }

        /// <summary>
        /// Create a new <see cref="IAuction"/> to be listed for the first time.
        /// </summary>
        public Auction(ulong id, ulong sellerCharacterId, uint itemId, uint stackCount, uint charges, float durability,
            ulong minimumBid, ulong buyoutPrice, TimeSpan duration)
        {
            Id                = id;
            SellerCharacterId = sellerCharacterId;
            ItemId            = itemId;
            StackCount        = stackCount;
            Charges           = charges;
            Durability        = durability;
            MinimumBid        = minimumBid;
            BuyoutPrice       = buyoutPrice;
            CreateTime        = DateTime.UtcNow;
            ExpirationTime    = DateTime.UtcNow + duration;

            saveMask = AuctionSaveMask.Create;
        }

        /// <summary>
        /// Returns if this <see cref="IAuction"/> is a buyout - <paramref name="amount"/> matches or exceeds
        /// <see cref="BuyoutPrice"/> (and a buyout price is actually set).
        /// </summary>
        public bool IsBuyout(ulong amount)
        {
            return BuyoutPrice > 0ul && amount >= BuyoutPrice;
        }

        /// <summary>
        /// Record a new high bid from the supplied character.
        /// </summary>
        public void PlaceBid(ulong bidderCharacterId, ulong amount)
        {
            CurrentBid           = amount;
            TopBidderCharacterId = bidderCharacterId;
            saveMask |= AuctionSaveMask.Bid;
        }

        /// <summary>
        /// Enqueue <see cref="IAuction"/> to be deleted from the database.
        /// </summary>
        public void EnqueueDelete(bool set)
        {
            if (set)
                saveMask |= AuctionSaveMask.Delete;
            else
                saveMask &= ~AuctionSaveMask.Delete;
        }

        public void Save(CharacterContext context)
        {
            if (saveMask == AuctionSaveMask.None)
                return;

            if ((saveMask & AuctionSaveMask.Create) != 0)
            {
                context.Add(new CharacterAuctionModel
                {
                    Id                   = Id,
                    CharacterId          = SellerCharacterId,
                    ItemId               = ItemId,
                    StackCount           = StackCount,
                    Charges              = Charges,
                    Durability           = Durability,
                    MinimumBid           = MinimumBid,
                    BuyoutPrice          = BuyoutPrice,
                    CurrentBid           = CurrentBid,
                    TopBidderCharacterId = TopBidderCharacterId,
                    CreateTime           = CreateTime,
                    ExpirationTime       = ExpirationTime
                });
            }
            else if ((saveMask & AuctionSaveMask.Delete) != 0)
            {
                var model = new CharacterAuctionModel
                {
                    Id = Id
                };

                context.Entry(model).State = EntityState.Deleted;
            }
            else if ((saveMask & AuctionSaveMask.Bid) != 0)
            {
                var model = new CharacterAuctionModel
                {
                    Id = Id
                };

                EntityEntry<CharacterAuctionModel> entity = context.Attach(model);

                model.CurrentBid = CurrentBid;
                entity.Property(p => p.CurrentBid).IsModified = true;

                model.TopBidderCharacterId = TopBidderCharacterId;
                entity.Property(p => p.TopBidderCharacterId).IsModified = true;
            }

            saveMask = AuctionSaveMask.None;
        }

        /// <summary>
        /// Build a <see cref="AuctionInfo"/> packet representation of this <see cref="IAuction"/>.
        /// </summary>
        public AuctionInfo Build()
        {
            return new AuctionInfo
            {
                AuctionId             = Id,
                OwnerCharacterId      = SellerCharacterId,
                MinimumBid            = MinimumBid,
                BuyoutPrice           = BuyoutPrice,
                CurrentBid            = CurrentBid,
                TopBidderCharacterId  = TopBidderCharacterId,
                ExpirationTime        = (ulong)Math.Max(0d, (ExpirationTime - DateTime.UtcNow).TotalSeconds),
                Item2Id               = ItemId,
                Quantity              = StackCount
            };
        }
    }
}
