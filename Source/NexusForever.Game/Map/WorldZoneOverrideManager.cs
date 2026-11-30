using System.Collections.Immutable;
using System.Numerics;
using NexusForever.Database;
using NexusForever.Database.World;
using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract;
using NexusForever.Shared;

namespace NexusForever.Game.Map
{
    /// <inheritdoc cref="IWorldZoneOverrideManager" />
    public sealed class WorldZoneOverrideManager : Singleton<WorldZoneOverrideManager>, IWorldZoneOverrideManager
    {
        private readonly record struct Override(ushort WorldId, float MinX, float MaxX, float MinY, float MaxY, float MinZ, float MaxZ, uint WorldZoneId);

        private ImmutableList<Override> overrides = ImmutableList<Override>.Empty;

        public void Initialise()
        {
            var builder = ImmutableList.CreateBuilder<Override>();
            foreach (WorldZoneOverrideModel model in DatabaseManager.Instance.GetDatabase<WorldDatabase>().GetWorldZoneOverrides())
            {
                builder.Add(new Override(model.WorldId, model.MinX, model.MaxX, model.MinY, model.MaxY, model.MinZ, model.MaxZ, model.WorldZoneId));
            }

            overrides = builder.ToImmutable();
        }

        public uint? GetOverride(ushort worldId, Vector3 position)
        {
            foreach (Override o in overrides)
            {
                if (o.WorldId != worldId)
                    continue;
                if (position.X < o.MinX || position.X > o.MaxX)
                    continue;
                if (position.Y < o.MinY || position.Y > o.MaxY)
                    continue;
                if (position.Z < o.MinZ || position.Z > o.MaxZ)
                    continue;

                return o.WorldZoneId;
            }

            return null;
        }

        public void AddOverride(ushort worldId, Vector3 corner0, Vector3 corner1, uint worldZoneId, string note)
        {
            var model = new WorldZoneOverrideModel
            {
                WorldId     = worldId,
                MinX        = Math.Min(corner0.X, corner1.X),
                MaxX        = Math.Max(corner0.X, corner1.X),
                MinY        = Math.Min(corner0.Y, corner1.Y),
                MaxY        = Math.Max(corner0.Y, corner1.Y),
                MinZ        = Math.Min(corner0.Z, corner1.Z),
                MaxZ        = Math.Max(corner0.Z, corner1.Z),
                WorldZoneId = worldZoneId,
                Note        = note
            };

            DatabaseManager.Instance.GetDatabase<WorldDatabase>().WorldZoneOverrideCreate(model);

            Initialise();
        }
    }
}
