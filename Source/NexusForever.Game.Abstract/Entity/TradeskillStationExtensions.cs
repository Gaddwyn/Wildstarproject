using NexusForever.Game.Static.Crafting;

namespace NexusForever.Game.Abstract.Entity
{
    public static class TradeskillStationExtensions
    {
        /// <summary>
        /// Returns whether a station/trainer id sourced from Creature2Entry (TradeSkillIdStation/
        /// TradeSkillIdTrainer) serves the supplied <see cref="TradeskillType"/> - uint.MaxValue is a sentinel
        /// value meaning "serves every tradeskill" (eg. a generic tradeskill terminal or trainer), not a real
        /// TradeskillType id.
        /// </summary>
        public static bool ServesTradeskill(this uint? stationOrTrainerId, TradeskillType tradeskill)
        {
            return stationOrTrainerId.HasValue
                && (stationOrTrainerId.Value == uint.MaxValue || stationOrTrainerId.Value == (uint)tradeskill);
        }
    }
}
