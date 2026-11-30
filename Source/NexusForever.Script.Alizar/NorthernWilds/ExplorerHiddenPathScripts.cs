using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared.Game;
using Path = NexusForever.Game.Static.PlayerPath.Path;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "Hidden Path" platforms (creature 12973) that an Explorer reveals in the Northern Wilds and who they are shown to.
    /// </summary>
    internal static class HiddenPathRegistry
    {
        // the creature of the platforms ("Hidden Path - Northern Wilds - Explorer Mission Object")
        public const uint PlatformCreatureId = 12973u;

        // platform -> guid of the player that revealed it and how long it stays
        public static readonly Dictionary<IWorldEntity, (uint PlayerGuid, TimeSpan Lifetime)> Platforms = [];

        // player -> platforms that they revealed and that are still there, by the object that revealed them
        private static readonly Dictionary<(uint PlayerGuid, uint SourceGuid), List<IWorldEntity>> BySource = [];

        public static void Add(IWorldEntity platform, uint playerGuid, uint sourceGuid, TimeSpan lifetime)
        {
            Platforms[platform] = (playerGuid, lifetime);

            if (!BySource.TryGetValue((playerGuid, sourceGuid), out List<IWorldEntity> list))
                BySource[(playerGuid, sourceGuid)] = list = [];

            list.Add(platform);
        }

        public static void Remove(IWorldEntity platform)
        {
            if (!Platforms.Remove(platform))
                return;

            foreach (List<IWorldEntity> list in BySource.Values)
                list.Remove(platform);
        }

        /// <summary>
        /// Remove the platforms that a player revealed with an object, activating the object again starts them over.
        /// </summary>
        public static void RemoveAll(uint playerGuid, uint sourceGuid)
        {
            if (!BySource.TryGetValue((playerGuid, sourceGuid), out List<IWorldEntity> list))
                return;

            foreach (IWorldEntity platform in list.ToList())
            {
                Remove(platform);
                platform.RemoveFromMap();
            }

            BySource.Remove((playerGuid, sourceGuid));
        }

        /// <summary>
        /// How far the origin of a platform is under the height that a player walks on it: the "Hidden Path" model is a thick rock slab (about 4.3 m over its origin), found from the
        /// screenshots of the user: with the origin at the height of the line the top of the nearest slab was out of the reach of a jump, with -1.8 it was still about 3.9 m over the ledge.
        /// </summary>
        /// <remarks>
        /// TODO: estimated from two screenshots, not measured. Lower it if the steps are too high, raise it if the player sinks into them.
        /// </remarks>
        public const float PlatformSurfaceOffset = -4.3f;

        /// <summary>
        /// Reveal a line of platforms for a player, from the first one after <paramref name="from"/> to one at <paramref name="to"/>.
        /// </summary>
        /// <remarks>
        /// The number of platforms is the one that keeps each step within what a jump covers (<paramref name="maxRise"/> up and <paramref name="maxRun"/> across).
        /// Where the map has terrain under a platform the platform is not lower than the terrain (the terrain climbs faster than the line on a cliff).
        /// </remarks>
        public static void Reveal(IWorldEntity source, ICreatureInfoManager creatureInfoManager, IPlayer player, Vector3 from, Vector3 to, float maxRise, float maxRun, TimeSpan lifetime)
        {
            ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(PlatformCreatureId);
            if (creatureInfo == null)
                return;

            RemoveAll(player.Guid, source.Guid);

            float rise       = MathF.Abs(to.Y - from.Y);
            float run        = Vector2.Distance(new Vector2(from.X, from.Z), new Vector2(to.X, to.Z));
            int count        = Math.Max(1, (int)MathF.Ceiling(MathF.Max(rise / maxRise, run / maxRun)));

            for (int i = 1; i <= count; i++)
            {
                Vector3 position = Vector3.Lerp(from, to, (float)i / count);

                float? terrain = source.Map?.GetTerrainHeight(position.X, position.Z);
                if (terrain.HasValue && terrain.Value < 3000f && terrain.Value + 0.3f > position.Y && terrain.Value - position.Y < 12f)
                    position.Y = terrain.Value + 0.3f;

                position.Y += PlatformSurfaceOffset;

                IWorldEntity platform = source.SummonFactory.Summon(creatureInfo, position, Vector3.Zero);
                Add(platform, player.Guid, source.Guid, lifetime);
            }

            player.VisibilityUpdate();
        }
    }

    /// <summary>
    /// A "Hidden Path" platform that an Explorer revealed: only they see it, and it crumbles after a while. The platform that is placed in the zone itself (one is, near the
    /// Camp Icefury vista) is a plain one that everybody sees.
    /// </summary>
    [ScriptFilterCreatureId(12973)]
    public class ExplorerHiddenPathPlatformEntityScript : IWorldEntityScript, ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        private IWorldEntity entity;
        private UpdateTimer lifetimeTimer;

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        public bool CanSeeMe(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player)
                return true;

            return !HiddenPathRegistry.Platforms.TryGetValue(entity, out var info) || player.Guid == info.PlayerGuid;
        }

        public void Update(double lastTick)
        {
            if (!HiddenPathRegistry.Platforms.TryGetValue(entity, out var info))
                return;

            lifetimeTimer ??= new UpdateTimer(info.Lifetime);
            lifetimeTimer.Update(lastTick);
            if (!lifetimeTimer.HasElapsed)
                return;

            HiddenPathRegistry.Remove(entity);
            entity.RemoveFromMap();
        }
    }

    /// <summary>
    /// The "Unusual Rock" (creature 12946, "Examining Unusual Rock") of the Explorer vista "Direct Survivors to Camp" (mission 35), halfway up the stone pillar between the
    /// Coldburrow Cavern and Camp Icefury: for an Explorer it makes a way up to the top of the pillar appear that closes again after a while.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (the video of the Explorer missions of the zone by CutenessDoom and the client data): "you'll need to interact with an explorer exclusive object to open a
    /// way up the pillar", the rock is at (4450.8, -728.1, -5524.5), the vista (WorldLocation2 8912) at (4469.87, -701.59, -5516.24), 26 m higher; the activation spell 55777 is
    /// "Instant Activate + Set Busy (35 s)" and is for the Explorer path only (prerequisite 2967). The platforms ("Hidden Path", creature 12973) are placed by the server in retail,
    /// none of them is in the sniffed data.
    /// </para>
    /// <para>
    /// TODO: everything about the platforms (a straight line from the rock to the vista, where they are, how many, for how long: <see cref="Lifetime"/>) is a guess. The pillar is
    /// a prop, the terrain under it is flat, so nothing tells where its surface is.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(12946)]
    public class UnusualRockEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // the vista of mission 35 (WorldLocation2 8912)
        private static readonly Vector3 Vista = new(4469.87f, -701.59f, -5516.24f);

        // a straight line again: the spiral (second version, around an axis a few metres inside) went into the body of the pillar and could not be climbed (a screenshot of the user).
        // The slabs are big (about 8 m wide and 4 m thick): with steps of 1.4 m (19 slabs) the user climbed but said that there were too many and that they were not placed to help to
        // climb, so the steps are 2.2 m higher (12 slabs), a jump that the ledges of the world ask for. The slabs are so wide that they can be far apart without a gap.
        private const float MaxRise = 2.2f;
        private const float MaxRun  = 6.0f;

        // the rock is busy for 35 seconds, the way is there a few seconds longer
        private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(40d);

        private readonly ICreatureInfoManager creatureInfoManager;

        private IWorldEntity entity;

        public UnusualRockEntityScript(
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
            if (activator.Path != Path.Explorer)
                return;

            HiddenPathRegistry.Reveal(entity, creatureInfoManager, activator, entity.Position, Vista, MaxRise, MaxRun, Lifetime);
        }
    }

    /// <summary>
    /// The two "Hidden Path" switches (creature 12982, "Revealing Path", Act III) of the Explorer surveillance mission "Sniper Support" (mission 36) at Camp Icefury: the first,
    /// at the base of the cliff, makes a way up appear for the Explorer that activates it, the second, further up, the way that goes on to the top.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (the video by CutenessDoom and the client data): "an interactive rock near its base that spawns a hidden path (keep climbing) and a second one further on that
    /// clears an otherwise impassable barrier"; the two switches are placed at (4590.9, -713.2, -5288.6) and (4643.4, -683.65, -5299.5), the vista (WorldLocation2 9286) is at
    /// (4614, -668, -5251) and they are for the Explorer path only (prerequisite 2967).
    /// </para>
    /// <para>
    /// TODO: the platforms are placed by the server in retail and none is in the sniffed data. Two lines of them (first switch to second switch, second switch to the vista) are a
    /// guess, and so is how long they stay (<see cref="Lifetime"/>): the "barrier" that the second switch clears is shown as the second line of platforms.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(12982)]
    public class HiddenPathSwitchEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private static readonly Vector3 FirstSwitch  = new(4590.925f, -713.1899f, -5288.584f);
        private static readonly Vector3 SecondSwitch = new(4643.363f, -683.6536f, -5299.523f);

        // the vista of mission 36 (WorldLocation2 9286)
        private static readonly Vector3 Vista = new(4614f, -668f, -5251f);

        // the same steps as the rock above: the video of the user shows the same pile of too many big slabs against the cliff (the two lines had about 20 slabs each, they now have 14
        // and 10)
        private const float MaxRise = 2.2f;
        private const float MaxRun  = 6.0f;

        // the lines are long (60 m), the Explorer needs time to run along them
        private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(45d);

        private readonly ICreatureInfoManager creatureInfoManager;

        private IWorldEntity entity;

        public HiddenPathSwitchEntityScript(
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
            if (activator.Path != Path.Explorer)
                return;

            // the switch that is placed the closest to the first one is the first
            bool first = Vector3.Distance(entity.Position, FirstSwitch) <= Vector3.Distance(entity.Position, SecondSwitch);

            Vector3 from = first ? FirstSwitch : SecondSwitch;
            Vector3 to   = first ? SecondSwitch : Vista;

            // the end of the first line is a little under the second switch so that it can be activated from it
            if (first)
                to.Y -= 1f;

            HiddenPathRegistry.Reveal(entity, creatureInfoManager, activator, from, to, MaxRise, MaxRun, Lifetime);
        }
    }
}
