using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Settler;
using NexusForever.Shared.Game;

namespace NexusForever.Game.Entity
{
    /// <summary>
    /// The entities of the world that a character took, and that are no longer shown to them: the "Discoveries" and the Explorer Trailblazing flags.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A "Discovery" (creatures 9804 to 11257, 34655, 73439, ...) is a glowing spot of the world that the player reveals with a short cast, "Uncovering
    /// Discovery" (spells 7105 and 83956, effects Activate, PathXpModify and Fluff). The creatures are not marked in any way, they are told apart by that
    /// activation spell. The spell gives Path experience, see <see cref="NexusForever.Game.Spell.Effect.Handler.SpellEffectPathXpModifyHandler"/>.
    /// </para>
    /// <para>
    /// A discovery comes back for the character after <see cref="DiscoveryRespawn"/>, an Explorer Trailblazing flag, taken by running through it, never does.
    /// TODO: the client data says neither, the first is a guess, the second is how the flags are described by the people that played them.
    /// </para>
    /// <para>
    /// What was taken is remembered by world, creature and position, since the identifiers of the entities are not stable.
    /// </para>
    /// </remarks>
    public class DiscoveryManager : IDiscoveryManager
    {
        // "Uncovering Discovery - Discovery Activate Spell - Tier 1" and the same spell of the second tier
        private static readonly uint[] DiscoverySpells = [7105u, 83956u];

        /// <summary>
        /// How long a discovery stays gone for the character that took it.
        /// </summary>
        private static readonly TimeSpan DiscoveryRespawn = TimeSpan.FromMinutes(10d);

        private static readonly TimeSpan ExpiryCheckInterval = TimeSpan.FromSeconds(5d);

        // a scanned entity is told apart from a taken one, that it also may be, by this bit of its creature id: it is not hidden
        private const uint ScannedFlag = 0x80000000u;

        private readonly record struct DiscoveryKey(ushort WorldId, uint CreatureId, int PositionX, int PositionZ);

        private readonly IPlayer owner;
        private readonly ulong characterId;

        // what the character took and when it comes back (null: never)
        private readonly Dictionary<DiscoveryKey, DateTime?> uncovered = new();

        // what is in the database, what has to be written and what has to be deleted from it
        private readonly HashSet<DiscoveryKey> persisted = new();
        private readonly HashSet<DiscoveryKey> changed = new();
        private readonly HashSet<DiscoveryKey> expired = new();

        private readonly UpdateTimer expiryTimer = new(ExpiryCheckInterval);

        /// <summary>
        /// Create a new <see cref="IDiscoveryManager"/> from <see cref="IPlayer"/> database model.
        /// </summary>
        public DiscoveryManager(IPlayer owner, CharacterModel model)
        {
            this.owner  = owner;
            characterId = owner.CharacterId;

            foreach (CharacterDiscoveryModel discoveryModel in model.Discovery)
            {
                var key = new DiscoveryKey(discoveryModel.WorldId, discoveryModel.CreatureId, discoveryModel.PositionX, discoveryModel.PositionZ);
                uncovered[key] = discoveryModel.ExpiresAt.HasValue ? DateTime.SpecifyKind(discoveryModel.ExpiresAt.Value, DateTimeKind.Utc) : null;
                persisted.Add(key);
            }
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            expiryTimer.Update(lastTick);
            if (!expiryTimer.HasElapsed)
                return;

            expiryTimer.Reset();

            if (uncovered.Count == 0)
                return;

            DateTime now = DateTime.UtcNow;
            List<DiscoveryKey> back = uncovered
                .Where(p => p.Value.HasValue && p.Value.Value <= now)
                .Select(p => p.Key)
                .ToList();
            if (back.Count == 0)
                return;

            foreach (DiscoveryKey key in back)
            {
                uncovered.Remove(key);
                changed.Remove(key);
                if (persisted.Contains(key))
                    expired.Add(key);
            }

            // the discoveries that are back are shown again
            owner.VisibilityUpdate();
        }

        /// <summary>
        /// Returns whether the supplied <see cref="IWorldEntity"/> is a "Discovery" of the world.
        /// </summary>
        public bool IsDiscovery(IWorldEntity entity)
        {
            uint[] spells = entity.CreatureInfo?.Entry?.Spell4IdActivate;
            if (spells == null)
                return false;

            foreach (uint spell in spells)
                if (spell != 0u && DiscoverySpells.Contains(spell))
                    return true;

            return false;
        }

        /// <summary>
        /// Returns whether this character took the supplied entity and it has not come back yet.
        /// </summary>
        public bool HasUncovered(IWorldEntity entity)
        {
            // the common case, asked for every entity that comes into sight
            if (uncovered.Count == 0)
                return false;

            return uncovered.TryGetValue(BuildKey(entity), out DateTime? expiresAt)
                && (expiresAt == null || expiresAt.Value > DateTime.UtcNow);
        }

        /// <summary>
        /// Mark the supplied entity as taken by this character.
        /// </summary>
        public void Uncover(IWorldEntity entity)
        {
            DiscoveryKey key = BuildKey(entity);

            uncovered[key] = IsDiscovery(entity)
                ? DateTime.UtcNow + DiscoveryRespawn
                : SettlerManager.IsResourceNode(entity.CreatureId) ? DateTime.UtcNow + SettlerManager.ResourceRespawn : null;
            changed.Add(key);
            expired.Remove(key);
        }

        /// <summary>
        /// Mark the supplied entity as taken by this character, it comes back to them after the supplied time.
        /// </summary>
        public void Uncover(IWorldEntity entity, TimeSpan respawn)
        {
            DiscoveryKey key = BuildKey(entity);

            uncovered[key] = DateTime.UtcNow + respawn;
            changed.Add(key);
            expired.Remove(key);
        }

        /// <summary>
        /// Returns whether this character, as a Scientist, already scanned the supplied entity.
        /// </summary>
        public bool HasScanned(IWorldEntity entity)
        {
            if (uncovered.Count == 0)
                return false;

            DiscoveryKey key = BuildKey(entity);
            return uncovered.ContainsKey(key with { CreatureId = key.CreatureId | ScannedFlag });
        }

        /// <summary>
        /// Mark the supplied entity as scanned by this character, it stays shown to them.
        /// </summary>
        /// <remarks>
        /// TODO: a scanned entity never comes back to be scanned again, the client data does not say if retail lets a Scientist scan it again after a while.
        /// </remarks>
        public void MarkScanned(IWorldEntity entity)
        {
            DiscoveryKey key = BuildKey(entity);
            key = key with { CreatureId = key.CreatureId | ScannedFlag };

            uncovered[key] = null;
            changed.Add(key);
            expired.Remove(key);
        }

        /// <summary>
        /// Return how many entities of the supplied creatures this character scanned.
        /// </summary>
        public int CountScanned(IReadOnlyCollection<uint> creatureIds)
        {
            return uncovered.Keys.Count(k => (k.CreatureId & ScannedFlag) != 0u && creatureIds.Contains(k.CreatureId & ~ScannedFlag));
        }

        private static DiscoveryKey BuildKey(IWorldEntity entity)
        {
            return new DiscoveryKey(
                (ushort)(entity.Map?.Entry?.Id ?? 0u),
                entity.CreatureInfo?.Entry?.Id ?? 0u,
                (int)MathF.Round(entity.Position.X * 10f),
                (int)MathF.Round(entity.Position.Z * 10f));
        }

        private CharacterDiscoveryModel BuildModel(DiscoveryKey key, DateTime? expiresAt)
        {
            return new CharacterDiscoveryModel
            {
                Id         = characterId,
                WorldId    = key.WorldId,
                CreatureId = key.CreatureId,
                PositionX  = key.PositionX,
                PositionZ  = key.PositionZ,
                ExpiresAt  = expiresAt
            };
        }

        /// <summary>
        /// Save what the character took, and delete what came back, to the database.
        /// </summary>
        public void Save(CharacterContext context)
        {
            foreach (DiscoveryKey key in changed)
            {
                CharacterDiscoveryModel model = BuildModel(key, uncovered[key]);
                if (persisted.Contains(key))
                    context.Update(model);
                else
                    context.Add(model);

                persisted.Add(key);
            }

            changed.Clear();

            foreach (DiscoveryKey key in expired)
            {
                context.Remove(BuildModel(key, null));
                persisted.Remove(key);
            }

            expired.Clear();
        }
    }
}
