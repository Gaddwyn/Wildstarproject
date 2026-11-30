using System.Collections.Generic;
using NexusForever.Game.Abstract.Entity;

namespace NexusForever.Game.Abstract.Loot
{
    public interface IGlobalLootManager
    {
        void Initialise();

        /// <summary>
        /// Roll and return the <see cref="ILootDrop"/>'s dropped by the supplied <see cref="ICreatureEntity"/> on death.
        /// </summary>
        List<ILootDrop> GenerateLoot(ICreatureEntity creature);

        /// <summary>
        /// Roll and return the <see cref="ILootDrop"/>'s configured against the supplied creature id, with no
        /// automatic per-level currency.
        /// </summary>
        List<ILootDrop> GenerateLoot(uint creatureId);
    }
}
