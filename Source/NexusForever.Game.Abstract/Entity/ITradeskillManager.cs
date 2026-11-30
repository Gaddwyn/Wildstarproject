using System.Numerics;
using NexusForever.Database.Character;
using NexusForever.Game.Static.Crafting;

namespace NexusForever.Game.Abstract.Entity
{
    public interface ITradeskillManager : IDatabaseCharacter, IEnumerable<IPlayerTradeskillEntry>
    {
        /// <summary>
        /// Returns if the <see cref="IPlayer"/> knows the supplied <see cref="TradeskillType"/>.
        /// </summary>
        bool HasTradeskill(TradeskillType tradeskill);

        /// <summary>
        /// Assign the supplied <see cref="TradeskillType"/> to the <see cref="IPlayer"/>.
        /// </summary>
        void Learn(TradeskillType tradeskill);

        /// <summary>
        /// Remove the supplied <see cref="TradeskillType"/> from the <see cref="IPlayer"/>.
        /// </summary>
        void Drop(TradeskillType tradeskill);

        /// <summary>
        /// Returns if the <see cref="IPlayer"/> has learned the supplied TradeskillSchematic2Id.
        /// </summary>
        bool HasSchematic(uint tradeskillSchematic2Id);

        /// <summary>
        /// Learn the supplied TradeskillSchematic2Id for the <see cref="IPlayer"/>, if not already known.
        /// </summary>
        void LearnSchematic(uint tradeskillSchematic2Id, Vector2 discoveryCoordinates = default);

        void SendInitialPackets();
    }
}
