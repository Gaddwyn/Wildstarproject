using System.Collections.Generic;
using NexusForever.Game.Abstract.Loot;
using NexusForever.Game.Static.Loot;
using NexusForever.Shared.Game;

namespace NexusForever.Game.Loot
{
    /// <summary>
    /// Tracks an in-progress Need/Greed roll for a single <see cref="ILootDrop"/> sitting on a corpse, shared
    /// between the eligible grouped looters that were present at the kill.
    /// </summary>
    public class LootRollSession
    {
        // auto-resolves with whatever responses came in so far once this elapses, so a disconnected/AFK
        // member can't hold the item hostage on the corpse forever
        private const double TimeoutSeconds = 30d;

        public ILootDrop Drop { get; }
        public IReadOnlyList<ulong> EligibleCharacterIds { get; }
        public Dictionary<ulong, LootRollAction> Responses { get; } = new();
        public Dictionary<ulong, int> RollValues { get; } = new();

        private readonly UpdateTimer timeout = new(TimeoutSeconds);

        public LootRollSession(ILootDrop drop, IReadOnlyList<ulong> eligibleCharacterIds)
        {
            Drop                 = drop;
            EligibleCharacterIds = eligibleCharacterIds;
        }

        public bool IsComplete => timeout.HasElapsed || Responses.Count >= EligibleCharacterIds.Count;

        public void Update(double lastTick)
        {
            timeout.Update(lastTick);
        }
    }
}
