using System;

namespace NexusForever.Database.Character.Model
{
    public class CharacterAuctionModel
    {
        public ulong Id { get; set; }
        public ulong CharacterId { get; set; }
        public uint ItemId { get; set; }
        public uint StackCount { get; set; }
        public uint Charges { get; set; }
        public float Durability { get; set; }
        public ulong MinimumBid { get; set; }
        public ulong BuyoutPrice { get; set; }
        public ulong CurrentBid { get; set; }
        public ulong TopBidderCharacterId { get; set; }
        public DateTime CreateTime { get; set; }
        public DateTime ExpirationTime { get; set; }

        public CharacterModel Character { get; set; }
    }
}
