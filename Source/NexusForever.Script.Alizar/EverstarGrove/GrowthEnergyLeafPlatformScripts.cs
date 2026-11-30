using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared.Game;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// The leaf platforms (creature 48731) that a player reveals with the "Growth Energy" and who they are shown to.
    /// </summary>
    internal static class LeafPlatformRegistry
    {
        // platform -> guid of the player that revealed it
        public static readonly Dictionary<IWorldEntity, uint> Owners = [];

        // player -> platforms that they have revealed and that are still there
        public static readonly Dictionary<uint, List<IWorldEntity>> ByPlayer = [];

        public static void Add(IWorldEntity platform, uint playerGuid)
        {
            Owners[platform] = playerGuid;

            if (!ByPlayer.TryGetValue(playerGuid, out List<IWorldEntity> platforms))
                ByPlayer[playerGuid] = platforms = [];

            platforms.Add(platform);
        }

        public static void Remove(IWorldEntity platform)
        {
            if (!Owners.Remove(platform, out uint playerGuid))
                return;

            if (ByPlayer.TryGetValue(playerGuid, out List<IWorldEntity> platforms))
            {
                platforms.Remove(platform);
                if (platforms.Count == 0)
                    ByPlayer.Remove(playerGuid);
            }
        }
    }

    /// <summary>
    /// The "Growth Energy" (creature 48741, "Revealing Path") of the Barkblight Nests surveillance mission (1528) of the Everstar Grove: a glowing ball of
    /// energy about halfway up the giant tree of the mission that, once activated, makes leaf platforms appear for the Explorer that activated it, a way up to
    /// the target area of the mission that crumbles after a short time.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known: the video of the Explorer missions of the zone (CutenessDoom) says "leaves as platforms about halfway up you will see a glowing ball of
    /// energy which [...] leaves that appear are temporary and will crumble after a short time"; the client data has "Everstar Grove Leaf Platform" (48731, a
    /// platform with the Deradune canopy leaf model, scale 1.2, "m1528 - Explorer Platform") and the ball (48741, activated with a 1.1 second cast named
    /// "Revealing Path"). The retail server placed the leaves itself: none of them is in the sniffed data.
    /// </para>
    /// <para>
    /// TODO: everything about where, how many, how high and for how long is a guess: <see cref="PlatformCount"/> leaves in a spiral of radius
    /// <see cref="SpiralRadius"/> around the line that goes from the ball (y -903) to the target area of the mission (WorldLocation2 21955, y -874.8), for
    /// <see cref="PlatformLifetime"/>. The trunk of the tree is not known: the leaves may be inside it.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(48741)]
    public class GrowthEnergyEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private const uint LeafPlatformCreatureId = 48731u;

        // the target area of mission 1528 (WorldLocation2 21955)
        private static readonly Vector3 TargetArea = new(-398f, -874.8f, -3667.8f);

        private const int PlatformCount     = 7;
        private const float SpiralRadius    = 4f;
        private const float SpiralStepAngle = MathF.PI / 2f;

        private readonly ICreatureInfoManager creatureInfoManager;

        private IWorldEntity entity;

        public GrowthEnergyEntityScript(
            ICreatureInfoManager creatureInfoManager)
        {
            this.creatureInfoManager = creatureInfoManager;
        }

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(LeafPlatformCreatureId);
            if (creatureInfo == null)
                return;

            // activating the ball again starts the leaves over
            if (LeafPlatformRegistry.ByPlayer.TryGetValue(activator.Guid, out List<IWorldEntity> previous))
            {
                foreach (IWorldEntity platform in previous.ToList())
                {
                    LeafPlatformRegistry.Remove(platform);
                    platform.RemoveFromMap();
                }
            }

            Vector3 start = entity.Position;
            for (int i = 1; i <= PlatformCount; i++)
            {
                float fraction = (float)i / PlatformCount;
                Vector3 centre = Vector3.Lerp(start, TargetArea, fraction);

                float angle = i * SpiralStepAngle;
                var position = new Vector3(
                    centre.X + MathF.Cos(angle) * SpiralRadius,
                    centre.Y,
                    centre.Z + MathF.Sin(angle) * SpiralRadius);

                IWorldEntity leaf = entity.SummonFactory.Summon(creatureInfo, position, Vector3.Zero);
                LeafPlatformRegistry.Add(leaf, activator.Guid);
            }

            activator.VisibilityUpdate();
        }

        /// <summary>
        /// How long the leaves stay.
        /// </summary>
        internal static readonly TimeSpan PlatformLifetime = TimeSpan.FromSeconds(30d);
    }

    /// <summary>
    /// A leaf platform that was revealed by a player: only they see it, and it crumbles after <see cref="GrowthEnergyEntityScript.PlatformLifetime"/>.
    /// </summary>
    [ScriptFilterCreatureId(48731)]
    public class EverstarLeafPlatformEntityScript : IWorldEntityScript, ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        private readonly UpdateTimer lifetimeTimer = new(GrowthEnergyEntityScript.PlatformLifetime);

        private IWorldEntity entity;

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        public bool CanSeeMe(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player)
                return true;

            return !LeafPlatformRegistry.Owners.TryGetValue(entity, out uint ownerGuid) || player.Guid == ownerGuid;
        }

        public void Update(double lastTick)
        {
            if (!LeafPlatformRegistry.Owners.ContainsKey(entity))
                return;

            lifetimeTimer.Update(lastTick);
            if (!lifetimeTimer.HasElapsed)
                return;

            LeafPlatformRegistry.Remove(entity);
            entity.RemoveFromMap();
        }
    }
}
