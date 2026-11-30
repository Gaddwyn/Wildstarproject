using NexusForever.Database.Character;
using NexusForever.Game.Static.Crafting;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IPlayerTradeskillEntry : IDatabaseCharacter
    {
        TradeskillType TradeskillId { get; set; }
        ulong CharacterId { get; set; }
        uint Tier { get; set; }
        uint Xp { get; set; }
        bool IsActive { get; set; }
    }
}
