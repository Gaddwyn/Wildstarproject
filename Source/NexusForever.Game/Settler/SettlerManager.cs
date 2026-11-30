using System.Numerics;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Spell;
using NexusForever.Game.Static.Spell;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Network.World.Message.Model.Spell;
using NexusForever.Game.Static.Entity;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.PlayerPath;
using NexusForever.Network.World.Message.Static;
using NexusForever.Shared;
using NLog;

namespace NexusForever.Game.Settler
{
    /// <summary>
    /// The improvements that a Settler builds at the depot of a hub (the "EXPANSION" missions): the depot opens the build window, the Settler pays the resources of an improvement
    /// and its structure is put up next to the depot.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Found with the client data and the video of the path (https://www.youtube.com/watch?v=nnWrAKr0vxw): the depot of a hub is the creature of its improvement groups
    /// (<see cref="PathSettlerImprovementGroupEntry.Creature2IdDepot"/>), the window of the client is its "BuildMap" addon (the <c>InvokeSettlerBuild</c> event of
    /// <see cref="ServerPathSettlerBuildInvoke"/>), the Build button sends <see cref="ClientPathSettlerImprovementBuildTier"/> and the window is closed by the
    /// <see cref="ServerPathSettlerBuildResult"/>. The client checks the resources of the Settler on its own (the cost of an improvement is in the data), the server checks them again
    /// and takes them.
    /// </para>
    /// <para>
    /// What the data does not say, and is guessed here: the structure is the creature whose activation spell is the display spell of the improvement (see
    /// <see cref="StructureCreatures"/>), put on a ring around the depot (all the display points of the Everstar Grove groups are the depot itself, except the one of the Aurin War
    /// Council), they all last as long as the world does, a second Settler pays the recontribution cost of the improvement that is already up and gets the credit of a build, and the
    /// state is not saved.
    /// </para>
    /// </remarks>
    public static class SettlerManager
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        // "Salvaged Machine Parts": the resource of the Settler of the Everstar Grove, taken from the nodes of the world (creature 25492, CollectableUnit)
        private const uint ResourceNodeCreatureId = 25492u;
        private const uint ResourceItemId = 14400u;

        // "you will randomly receive one or two parts" from a node (video of the Settler path of the Northern Wilds by CutenessDoom)
        private const uint ResourceNodeAmountMin = 1u;
        private const uint ResourceNodeAmountMax = 2u;

        /// <summary>
        /// How long a resource node stays gone for the Settler that took it.
        /// </summary>
        public static readonly TimeSpan ResourceRespawn = TimeSpan.FromMinutes(5d);

        // the creatures that make the structure of an improvement group, with their offset (x, z) from its position. Found by the activation spell of the creature = the
        // display spell of the improvement (Spell4IdDisplay)
        private static readonly Dictionary<uint /*PathSettlerImprovementGroup*/, (uint Creature, float X, float Z)[]> StructureCreatures = new()
        {
            // Attribute Boost Selector: "Basic Attribute Enhancement Station", activation spell 31308 (the bar of the damage, heal and defense boosters)
            { 732u, [(25697u, 0f, 0f)] }, { 734u, [(25697u, 0f, 0f)] }, { 736u, [(25697u, 0f, 0f)] },

            // Maximum Health Booster: "Basic Max Health Station", activation spell 31494
            { 733u, [(25864u, 0f, 0f)] }, { 735u, [(25864u, 0f, 0f)] }, { 737u, [(25864u, 0f, 0f)] },

            // Travel Speed Booster: "Basic Travel Speed Station", activation spell 24948
            { 2231u, [(25855u, 0f, 0f)] },

            // Digitally Linked Banking Box: "Settler Digital Bank Box", the template creature of the bank improvement (ActivationFlags 1, its display spell 40755 has no effect)
            { 2619u, [(18838u, 0f, 0f)] },

            // Aurin War Council: the display spell 41399 has no effect and the "Construction Cloud" (51367) is an invisible model. What the video shows once it is built (found with the
            // user, 6:20 to 6:47): "Commander Durek" at a holo table (creature 51371, "Everstar Grove - Commander Durek - Settler - Flavor Holo"), a "Basic Shield Capacity Booster" (25867,
            // spell 31497) and the "Basic Experience Station" (25861, spell 25859: +10% experience for 10 minutes, the bonus module). Their places around the display point are guessed
            // and the holo table itself, if it is a prop and not part of the model of Durek, is not in the creature data.
            // Added on request of the user: the three flavor NPCs of the same improvement in the data ("Settler Improvment - Flavor - DJU"): Drill Sergeant 51342, Mordesh War Captain 51368
            // and Aurin War Captain 51369, close to Durek so that they do not stand in the way.
            { 1453u, [(51371u, 0f, 0f), (25867u, 3.5f, 0f), (25861u, -3.5f, 0f), (51369u, 2f, 2.5f), (51368u, -2f, 2.5f), (51342u, 0f, 4.5f)] },

            // The Northern Wilds, found the same way. Settler's Reach (hub 46): Medical Station Health Booster 11 = "Medical Station - Settler Imp - Northern Wilds" (16579, activation
            // spell 31494 like the Max Health Station), Shield Charging Booster 12 = "Basic Shield Charging Booster" (25873, spell 31503), Assault Power Infuser 13 = "Assault Power
            // Infuser" (62373, spell 72139), Digitally Linked Banking Box 2618 = the bank box of the Everstar Grove (18838)
            { 11u, [(16579u, 0f, 0f)] }, { 12u, [(25873u, 0f, 0f)] }, { 13u, [(62373u, 0f, 0f)] }, { 2618u, [(18838u, 0f, 0f)] },

            // Icefury (hub 47): Exile Mortar Strike Team 10: the mortar of the mission ("Exile Mortar - Settler Mission - Northern Wilds Act III", 18714) and its two "Exile Mortar Team"
            // (18810 and 18813) next to it, at its display point. How the mortar is used against the Dominion forces (the text of mission 651) is not known: the creatures only appear.
            { 10u, [(18714u, 0f, 0f), (18810u, 2.5f, 0f), (18813u, -2.5f, 0f)] },

            // Coldburrow (hub 48): Travel Speed Booster 15 (25855, like 2231), Shield Booster 16 (25867, spell 31497), Critical Hit Enhancer 17 (25876, spell 31507).
            { 15u, [(25855u, 0f, 0f)] }, { 16u, [(25867u, 0f, 0f)] }, { 17u, [(25876u, 0f, 0f)] },

            // The Militia Outpost 14 (display spell 40033, no effect) has no creature in the client data that points at it. The video of the Settler path of the zone (CutenessDoom) says that it
            // "spawns a small barricade and two soldiers": the barricade is the "Unbuilt Barricade" of the generic Settler infrastructure (30221, "Exile Barricade - Generic Minfrastructure -
            // Settler", a Simple creature; the built one, 31601, is of the Player type which cannot be summoned), the soldiers are two "Pioneering League Rifleman" (14226, "Exile Rifleman -
            // Algoroc T2 - Settler", faction 171). All three are guesses, no creature of the data is named for this improvement.
            { 14u, [(30221u, 0f, 0f), (14226u, 2f, 1.5f), (14226u, -2f, 1.5f)] }
        };

        // how far from the depot the structures stand
        private const float StructureRadius = 7f;

        // how far a Settler can be from the depot to build
        private const float BuildRange = 40f;

        private sealed class BuiltImprovement
        {
            public int Tier { get; set; }
            public uint BundleCount { get; set; } = 1u;
            public List<string> Owners { get; } = [];
            public List<uint> StructureGuids { get; } = [];

            // when the improvement ends, null for the ones that last (the groups with the flag 4: the UI of the client calls them "Built" instead of a time, a guess)
            public DateTime? ExpiresAt { get; set; }

            // the construction cloud of the groups that are put up under one: when its visual starts, when the structure appears and when the cloud goes
            public List<uint> CloudGuids { get; } = [];
            public Dictionary<uint /*cloud guid*/, uint /*casting id*/> CloudCastingIds { get; } = [];
            public DateTime? CloudVisualAt { get; set; }
            public DateTime? StructureAt { get; set; }
            public DateTime? CloudEndsAt { get; set; }
        }

        // The Aurin War Council is built under a big construction cloud (found with the user, in the video at 6:04 to 6:50): the creature "Construction Cloud" 51367 is an invisible
        // model (InvisibleMan), the cloud itself is a visual that the creature has no data for. The spell 75735 "SE14 - Effigy - Smoke Cloud" has a single Fluff effect and a visual
        // group (20165) that is only the 9 m Smoke_ConstructionCloud model on its caster: it is cast from the creature as the cloud, a guess. The structure appears under the cloud.
        private static readonly HashSet<uint> ConstructedGroups = [1453u];
        private const uint ConstructionCloudCreatureId = 51367u;
        private const uint ConstructionCloudSpellId = 75735u;
        // the user asked for a cloud on each side of the one at the display point: how far they are from it (the cloud is 9 m wide)
        private const float CloudSideOffset = 8f;
        private static readonly TimeSpan CloudVisualDelay = TimeSpan.FromSeconds(0.6d);
        private static readonly TimeSpan CloudStructureDelay = TimeSpan.FromSeconds(5d);
        private static readonly TimeSpan CloudDuration = TimeSpan.FromSeconds(7d);

        private const uint GroupFlagInfiniteDuration = 4u;

        // the depots, found once
        private static readonly Lazy<HashSet<uint>> depotCreatureIds = new(() =>
            GameTableManager.Instance.PathSettlerImprovementGroup.Entries.Where(g => g.Creature2IdDepot != 0u).Select(g => g.Creature2IdDepot).ToHashSet());

        // what is built, by world (the structures are summons of the depot of the world)
        private static readonly ConditionalWeakTable<IBaseMap, Dictionary<uint /*group*/, BuiltImprovement>> built = new();

        /// <summary>
        /// Returns whether the supplied creature is the depot of a Settler hub.
        /// </summary>
        public static bool IsDepot(uint creatureId)
        {
            return depotCreatureIds.Value.Contains(creatureId);
        }

        /// <summary>
        /// Invoked each world tick for the supplied entity: the improvements of a depot that are over are taken down.
        /// </summary>
        public static void Update(IWorldEntity depot)
        {
            if (depot.Map == null || !depotCreatureIds.Value.Contains(depot.CreatureId))
                return;

            if (!built.TryGetValue(depot.Map, out Dictionary<uint, BuiltImprovement> state) || state.Count == 0)
                return;

            DateTime now = DateTime.UtcNow;
            foreach ((uint groupId, BuiltImprovement improvement) in state.ToList())
            {
                PathSettlerImprovementGroupEntry group = GameTableManager.Instance.PathSettlerImprovementGroup.GetEntry(groupId);
                if (group == null || group.Creature2IdDepot != depot.CreatureId)
                    continue;

                UpdateConstruction(depot, group, improvement, now);

                if (!improvement.ExpiresAt.HasValue || improvement.ExpiresAt.Value > now)
                    continue;

                foreach (uint guid in improvement.StructureGuids)
                    depot.SummonFactory.Unsummon(guid);

                EndCloud(depot, improvement);

                state.Remove(groupId);

                depot.EnqueueToVisible(new ServerPathSettlerBuildStatus
                {
                    PathSettlerHubId = (ushort)group.PathSettlerHubId,
                    Status           = BuildStatus(group, state)
                }, true);

                log.Debug($"The improvement {groupId} of the depot {depot.Guid} is over.");
            }
        }

        /// <summary>
        /// The steps of a construction under a cloud: the visual of the cloud once the creature is in sight, the structure, the end of the cloud.
        /// </summary>
        private static void UpdateConstruction(IWorldEntity depot, PathSettlerImprovementGroupEntry group, BuiltImprovement improvement, DateTime now)
        {
            if (improvement.CloudVisualAt.HasValue && now >= improvement.CloudVisualAt.Value && improvement.CloudGuids.Count > 0)
            {
                improvement.CloudVisualAt = null;

                foreach (uint cloudGuid in improvement.CloudGuids)
                {
                    IWorldEntity cloud = depot.Map.GetEntity<IWorldEntity>(cloudGuid);
                    if (cloud != null)
                        improvement.CloudCastingIds[cloudGuid] = CastVisual(cloud, ConstructionCloudSpellId);
                }
            }

            if (improvement.StructureAt.HasValue && now >= improvement.StructureAt.Value)
            {
                improvement.StructureAt = null;
                SpawnStructure(depot, group, improvement);
            }

            if (improvement.CloudEndsAt.HasValue && now >= improvement.CloudEndsAt.Value)
                EndCloud(depot, improvement);
        }

        private static void EndCloud(IWorldEntity depot, BuiltImprovement improvement)
        {
            improvement.CloudVisualAt = null;
            improvement.CloudEndsAt   = null;

            foreach (uint cloudGuid in improvement.CloudGuids)
            {
                IWorldEntity cloud = depot.Map.GetEntity<IWorldEntity>(cloudGuid);
                if (cloud != null && improvement.CloudCastingIds.TryGetValue(cloudGuid, out uint castingId))
                {
                    cloud.EnqueueToVisible(new ServerSpellFinish
                    {
                        ServerUniqueId = castingId
                    }, true);
                }

                depot.SummonFactory.Unsummon(cloudGuid);
            }

            improvement.CloudGuids.Clear();
            improvement.CloudCastingIds.Clear();
        }

        /// <summary>
        /// Show the visuals of a spell on a unit, nothing of the spell is executed: only its start and go are sent, to the players that see the unit. Returns the casting id.
        /// </summary>
        private static uint CastVisual(IWorldEntity caster, uint spell4Id)
        {
            uint castingId = GlobalSpellManager.Instance.NextCastingId;
            var position = new Position(caster.Position);

            caster.EnqueueToVisible(new ServerSpellStart
            {
                ServerUniqueId  = castingId,
                Spell4Id        = spell4Id,
                CasterId        = caster.Guid,
                PrimaryTargetId = caster.Guid,
                FieldPosition   = position,
                Yaw             = caster.Rotation.X,
                InitialPositionData =
                [
                    new ServerSpellStart.InitialPosition
                    {
                        UnitId      = caster.Guid,
                        TargetFlags = 3,
                        Position    = position,
                        Yaw         = caster.Rotation.X
                    }
                ]
            }, true);

            var targetInfo = new TargetInfo
            {
                UnitId        = caster.Guid,
                Ndx           = 0,
                TargetFlags   = SpellEffectTargetFlags.Caster | SpellEffectTargetFlags.ExplicitTarget,
                InstanceCount = 1,
                CombatResult  = CombatResult.Hit
            };

            var effectManager = LegacyServiceProvider.Provider.GetService<IGlobalSpellEffectManager>();
            foreach (Spell4EffectsEntry effect in GameTableManager.Instance.Spell4Effects.Entries.Where(e => e.SpellId == spell4Id))
            {
                targetInfo.EffectInfoData.Add(new EffectInfo
                {
                    Spell4EffectId = effect.Id,
                    EffectUniqueId = effectManager.NextEffectId,
                    DelayTime      = 0u,
                    TimeRemaining  = -1
                });
            }

            caster.EnqueueToVisible(new ServerSpellGo
            {
                ServerUniqueId     = castingId,
                PrimaryDestination = position,
                TargetInfoData     = [targetInfo],
                InitialPositionData =
                [
                    new InitialPosition
                    {
                        UnitId      = caster.Guid,
                        TargetFlags = 3,
                        Position    = position,
                        Yaw         = caster.Rotation.X
                    }
                ]
            }, true);

            return castingId;
        }

        /// <summary>
        /// Tell <see cref="IPlayer"/> what is built in the hubs of the zone they entered.
        /// </summary>
        public static void SendStatuses(IPlayer player)
        {
            if (player.Zone == null || player.Map == null || !built.TryGetValue(player.Map, out Dictionary<uint, BuiltImprovement> state) || state.Count == 0)
                return;

            foreach (IGrouping<uint, PathSettlerImprovementGroupEntry> hubGroups in GameTableManager.Instance.PathSettlerImprovementGroup.Entries
                .Where(g => state.ContainsKey(g.Id))
                .GroupBy(g => g.PathSettlerHubId))
            {
                player.Session.EnqueueMessageEncrypted(new ServerPathSettlerBuildStatusList
                {
                    PathSettlerHubId         = (ushort)hubGroups.Key,
                    ImprovementGroupStatuses = GameTableManager.Instance.PathSettlerImprovementGroup.Entries
                        .Where(g => g.PathSettlerHubId == hubGroups.Key)
                        .Select(g => BuildStatus(g, state))
                        .ToList()
                });
            }
        }

        // The "Minfrastructure" of the Settler (creature descriptions "... - Generic Minfrastructure - Settler"): an unbuilt object that a Settler builds with the activation spell 1817
        // ("Constructing", 2 s, the construction cloud of the visual group 5145 on its target), and the built object. Only the Aurin Tent of the Bloodbloom Vale is placed in the
        // Everstar Grove sniff (3 of them): "Unbuilt Tent" 48671 is a Marauder crate model at scale 0.5, "Aurin Tent - Settler - Minfrastructure" 48674 the tent (display PRP_Aurin_Tent_000).
        // The built creature takes the place of the unbuilt one for everybody and stays until the world restarts (a guess: how long retail keeps it is not in the data).
        private static readonly Dictionary<uint /*unbuilt*/, uint /*built*/> Minfrastructures = new()
        {
            { 48671u, 48674u }
        };

        /// <summary>
        /// Returns whether the supplied creature is an unbuilt Minfrastructure of the Settler.
        /// </summary>
        public static bool IsMinfrastructure(uint creatureId)
        {
            return Minfrastructures.ContainsKey(creatureId);
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> built the supplied unbuilt Minfrastructure: the built creature takes its place.
        /// </summary>
        public static void OnMinfrastructureBuilt(IPlayer player, IWorldEntity unbuilt)
        {
            if (player.Path != Static.PlayerPath.Path.Settler || !Minfrastructures.TryGetValue(unbuilt.CreatureId, out uint builtCreatureId))
                return;

            ICreatureInfo builtInfo = LegacyServiceProvider.Provider.GetService<ICreatureInfoManager>().GetCreatureInfo(builtCreatureId);
            IBaseMap map = unbuilt.Map;
            if (builtInfo == null || map == null)
                return;

            Vector3 position = unbuilt.Position;
            Vector3 rotation = unbuilt.Rotation;

            unbuilt.RemoveFromMap();

            IWorldEntity built = LegacyServiceProvider.Provider.GetService<IEntityFactory>().CreateWorldEntity(builtInfo.Entry.CreationTypeEnum);
            built.Initialise(builtInfo);
            built.Rotation = rotation;
            built.AddToMap(map, position);

            log.Debug($"{player.Name} built the Minfrastructure {unbuilt.CreatureId} at {position}: it is now the creature {builtCreatureId}.");
        }

        /// <summary>
        /// Returns whether the supplied creature is a resource node of the Settler.
        /// </summary>
        public static bool IsResourceNode(uint creatureId)
        {
            return creatureId == ResourceNodeCreatureId;
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> activated the supplied depot: the build window of the hub is shown to the Settler.
        /// </summary>
        public static void OpenBuildWindow(IPlayer player, IWorldEntity depot)
        {
            if (player.Path != Static.PlayerPath.Path.Settler)
                return;

            List<PathSettlerImprovementGroupEntry> groups = GetGroups(depot.CreatureId).ToList();
            if (groups.Count == 0)
                return;

            uint hubId = groups[0].PathSettlerHubId;
            Dictionary<uint, BuiltImprovement> state = GetState(depot.Map);

            player.Session.EnqueueMessageEncrypted(new ServerPathSettlerBuildStatusList
            {
                PathSettlerHubId          = (ushort)hubId,
                ImprovementGroupStatuses  = groups.Select(g => BuildStatus(g, state)).ToList()
            });

            player.Session.EnqueueMessageEncrypted(new ServerPathSettlerBuildInvoke
            {
                SettlerHubUnitId                = depot.Guid,
                PathSettlerImprovementGroupIds  = groups.Select(g => g.Id).ToList()
            });

            log.Debug($"{player.Name} opened the build window of the hub {hubId} at the depot {depot.Guid}.");
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> asks to build the supplied tier of the supplied improvement group (<see cref="ClientPathSettlerImprovementBuildTier"/>).
        /// </summary>
        public static void BuildTier(IPlayer player, uint groupId, uint tier)
        {
            log.Debug($"{player.Name} asks to build the tier {tier} of the group {groupId}.");

            if (player.Path != Static.PlayerPath.Path.Settler)
            {
                log.Warn($"{player.Name} asks to build but is not a Settler.");
                return;
            }

            PathSettlerImprovementGroupEntry group = GameTableManager.Instance.PathSettlerImprovementGroup.GetEntry(groupId);
            if (group == null || tier >= 4u)
            {
                log.Warn($"{player.Name} asks to build the unknown group {groupId} or tier {tier}.");
                return;
            }

            // the tier is zero based (the first tier is 0), a client that sends it one based asks for the first tier with a 1 when the group has only one
            uint improvementId = GetTierImprovementId(group, tier);
            if (improvementId == 0u && tier > 0u && GetTierImprovementId(group, tier - 1u) != 0u)
            {
                log.Warn($"The tier {tier} of the group {groupId} has no improvement, the tier {tier - 1u} is taken.");
                tier--;
                improvementId = GetTierImprovementId(group, tier);
            }

            PathSettlerImprovementEntry improvement = improvementId != 0u ? GameTableManager.Instance.PathSettlerImprovement.GetEntry(improvementId) : null;
            PathSettlerHubEntry hub = GameTableManager.Instance.PathSettlerHub.GetEntry(group.PathSettlerHubId);
            if (improvement == null || hub == null)
            {
                log.Warn($"The tier {tier} of the group {groupId} has no improvement ({improvementId}) or hub ({group.PathSettlerHubId}).");
                return;
            }

            IWorldEntity depot = player.GetVisibleCreature<IWorldEntity>(group.Creature2IdDepot)
                .FirstOrDefault(d => Vector3.Distance(d.Position, player.Position) <= BuildRange);
            if (depot == null)
            {
                log.Warn($"{player.Name} asked to build the group {groupId} away from its depot.");
                return;
            }

            Dictionary<uint, BuiltImprovement> state = GetState(depot.Map);
            state.TryGetValue(groupId, out BuiltImprovement current);

            // a tier that is up is a contribution that adds to it, which is paid less
            bool recontribution = current != null && current.Tier >= (int)tier;
            if (recontribution && current.BundleCount >= group.MaxBundleCount)
            {
                log.Warn($"The group {groupId} cannot take more contributions.");
                return;
            }

            uint[] items = [hub.Item2IdResource00, hub.Item2IdResource01, hub.Item2IdResource02];
            uint[] costs = recontribution
                ? [improvement.CountRecontributionResource00, improvement.CountRecontributionResource01, improvement.CountRecontributionResource02]
                : [improvement.CountResource00, improvement.CountResource01, improvement.CountResource02];

            // the resources count in the bags and in the supply satchel (the Settler sends them there with a right click: the client counts both, found with the user)
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != 0u && costs[i] != 0u && GetOwnedCount(player, items[i]) < costs[i])
                {
                    log.Warn($"{player.Name} does not have the {costs[i]} of the item {items[i]} for the group {groupId}, the bags hold {player.Inventory.GetItemCount(items[i])} " +
                        $"and the supply satchel {player.SupplySatchelManager.GetAmountByItemId(items[i])}.");
                    return;
                }
            }

            for (int i = 0; i < items.Length; i++)
                if (items[i] != 0u && costs[i] != 0u)
                    Pay(player, items[i], costs[i]);

            bool firstContribution = current == null || !current.Owners.Contains(player.Name);

            if (current == null || current.Tier < (int)tier)
            {
                if (current != null)
                {
                    foreach (uint guid in current.StructureGuids)
                        depot.SummonFactory.Unsummon(guid);

                    current.StructureGuids.Clear();
                }

                current ??= new BuiltImprovement();
                current.Tier = (int)tier;
                state[groupId] = current;
                BeginConstruction(depot, group, current);
            }
            else if (recontribution)
                current.BundleCount++;

            // an improvement that does not last gets a bundle of time with each contribution
            if ((group.PathSettlerImprovementGroupFlags & GroupFlagInfiniteDuration) == 0u)
            {
                DateTime start = current.ExpiresAt.HasValue && current.ExpiresAt.Value > DateTime.UtcNow ? current.ExpiresAt.Value : DateTime.UtcNow;
                current.ExpiresAt = start + TimeSpan.FromMilliseconds(group.DurationPerBundleMs);
            }

            if (firstContribution)
                current.Owners.Add(player.Name);

            player.Session.EnqueueMessageEncrypted(new ServerPathSettlerBuildStatus
            {
                PathSettlerHubId = (ushort)hub.Id,
                Status           = BuildStatus(group, state)
            });

            player.Session.EnqueueMessageEncrypted(new ServerPathSettlerHubUpdate
            {
                PathSettlerHubId        = hub.Id,
                AvenueEconomyValue      = GetAvenueValue(hub.Id, 0u, state),
                AvenueSecurityValue     = GetAvenueValue(hub.Id, 1u, state),
                AvenueQualityOfLifeValue = GetAvenueValue(hub.Id, 2u, state)
            });

            // closes the build window of the client
            player.Session.EnqueueMessageEncrypted(new ServerPathSettlerBuildResult
            {
                Result                         = 0u,
                Unknown                        = group.Id,
                PathSettlerImprovementGroupId  = group.Id
            });

            log.Debug($"{player.Name} built the tier {tier} of the group {groupId} at the depot {depot.Guid} (recontribution {recontribution}, first contribution {firstContribution}).");

            if (firstContribution)
                player.PathManager.ReportSettlerImprovementBuilt(hub.Id);
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> took the supplied resource node: the Settler gets the resource, the node is gone for them for a while.
        /// </summary>
        public static void OnResourceCollected(IPlayer player, IWorldEntity node)
        {
            if (player.Path != Static.PlayerPath.Path.Settler)
                return;

            player.Inventory.ItemCreate(InventoryLocation.Inventory, ResourceItemId, (uint)Random.Shared.Next((int)ResourceNodeAmountMin, (int)ResourceNodeAmountMax + 1), ItemUpdateReason.Loot);

            player.DiscoveryManager.Uncover(node);
            player.VisibilityUpdate();
        }

        private static uint GetOwnedCount(IPlayer player, uint itemId)
        {
            return player.Inventory.GetItemCount(itemId) + player.SupplySatchelManager.GetAmountByItemId(itemId);
        }

        /// <summary>
        /// Take the amount from the bags first and then from the supply satchel.
        /// </summary>
        private static void Pay(IPlayer player, uint itemId, uint amount)
        {
            uint fromBags = Math.Min(amount, player.Inventory.GetItemCount(itemId));
            if (fromBags > 0u)
                player.Inventory.ItemDelete(itemId, fromBags, ItemUpdateReason.SettlerImprovementConsumeResource);

            if (amount > fromBags)
                player.SupplySatchelManager.RemoveAmountByItemId(itemId, amount - fromBags);
        }

        private static IEnumerable<PathSettlerImprovementGroupEntry> GetGroups(uint depotCreatureId)
        {
            return GameTableManager.Instance.PathSettlerImprovementGroup.Entries.Where(g => g.Creature2IdDepot == depotCreatureId);
        }

        private static uint GetTierImprovementId(PathSettlerImprovementGroupEntry group, uint tier)
        {
            return tier switch
            {
                0u => group.PathSettlerImprovementIdTier00,
                1u => group.PathSettlerImprovementIdTier01,
                2u => group.PathSettlerImprovementIdTier02,
                _  => group.PathSettlerImprovementIdTier03
            };
        }

        private static Dictionary<uint, BuiltImprovement> GetState(IBaseMap map)
        {
            return built.GetOrCreateValue(map);
        }

        private static SettlerImprovementGroupStatus BuildStatus(PathSettlerImprovementGroupEntry group, Dictionary<uint, BuiltImprovement> state)
        {
            state.TryGetValue(group.Id, out BuiltImprovement current);

            return new SettlerImprovementGroupStatus
            {
                PathSettlerImprovementGroupId = (ushort)group.Id,
                Tier                          = current?.Tier ?? -1,
                RemainingTimeMS               = current?.ExpiresAt != null ? (uint)Math.Max((current.ExpiresAt.Value - DateTime.UtcNow).TotalMilliseconds, 0d) : 0u,
                BundleCount                   = current?.BundleCount ?? 0u
            };
        }

        /// <summary>
        /// The value that the built improvements of the hub give to the avenue.
        /// </summary>
        private static uint GetAvenueValue(uint hubId, uint avenue, Dictionary<uint, BuiltImprovement> state)
        {
            uint value = 0u;
            foreach (PathSettlerImprovementGroupEntry group in GameTableManager.Instance.PathSettlerImprovementGroup.Entries
                .Where(g => g.PathSettlerHubId == hubId && g.SettlerAvenueTypeEnum == avenue))
            {
                if (state.TryGetValue(group.Id, out BuiltImprovement current))
                    value += group.ContributionValue + (uint)current.Tier * group.PerTierBonusContributionValue;
            }

            return value;
        }

        /// <summary>
        /// Where the structure of the improvement is: on a ring around the depot where each group of the hub has its place, or at the display point of the group when it is not the
        /// depot. The height is the one of the terrain where there is one.
        /// </summary>
        private static Vector3 GetStructurePosition(IWorldEntity depot, PathSettlerImprovementGroupEntry group)
        {
            return GetStructurePosition(depot, group, out _);
        }

        /// <summary>
        /// Same, <paramref name="onTerrain"/> says whether the position follows the terrain (the ring around the depot) or is the exact one of a display point.
        /// </summary>
        private static Vector3 GetStructurePosition(IWorldEntity depot, PathSettlerImprovementGroupEntry group, out bool onTerrain)
        {
            onTerrain = true;
            Vector3 position;
            WorldLocation2Entry displayPoint = group.WorldLocation2IdDisplayPoint != 0u
                ? GameTableManager.Instance.WorldLocation2.GetEntry(group.WorldLocation2IdDisplayPoint)
                : null;

            Vector3 displayPosition = displayPoint != null ? new Vector3(displayPoint.Position0, displayPoint.Position1, displayPoint.Position2) : depot.Position;
            if (Vector3.Distance(displayPosition, depot.Position) > 3f)
            {
                // the display point of the Aurin War Council is 14 m above the ground under it (-909.2 against about -923 for the props around): its own height put the camp, the
                // clouds and the stations too high in the air for the user (its building, which would be there, is not in the data), so they stand on the terrain under it
                onTerrain = true;
                return displayPosition;
            }
            else
            {
                List<uint> hubGroups = GameTableManager.Instance.PathSettlerImprovementGroup.Entries
                    .Where(g => g.PathSettlerHubId == group.PathSettlerHubId && g.Creature2IdDepot == group.Creature2IdDepot)
                    .Select(g => g.Id)
                    .OrderBy(id => id)
                    .ToList();

                int index = Math.Max(hubGroups.IndexOf(group.Id), 0);
                float angle = MathF.PI * 2f / Math.Max(hubGroups.Count, 1) * index;
                position = new Vector3(
                    depot.Position.X + MathF.Cos(angle) * StructureRadius,
                    depot.Position.Y,
                    depot.Position.Z + MathF.Sin(angle) * StructureRadius);
            }

            float? height = depot.Map.GetTerrainHeight(position.X, position.Z);
            if (height.HasValue)
                position.Y = height.Value;

            return position;
        }

        /// <summary>
        /// Start the construction of the improvement: its structure at once, or under a construction cloud for the groups that have one.
        /// </summary>
        private static void BeginConstruction(IWorldEntity depot, PathSettlerImprovementGroupEntry group, BuiltImprovement improvement)
        {
            if (!ConstructedGroups.Contains(group.Id))
            {
                SpawnStructure(depot, group, improvement);
                return;
            }

            ICreatureInfo cloudInfo = LegacyServiceProvider.Provider.GetService<ICreatureInfoManager>().GetCreatureInfo(ConstructionCloudCreatureId);
            if (cloudInfo == null)
            {
                SpawnStructure(depot, group, improvement);
                return;
            }

            // a contribution to a group that is being built does not start another cloud
            EndCloud(depot, improvement);

            // the cloud of the display point and one on each side of it, along the line that crosses the way from the depot
            Vector3 position = GetStructurePosition(depot, group, out bool onTerrain);
            Vector3 way = new(position.X - depot.Position.X, 0f, position.Z - depot.Position.Z);
            way = way.LengthSquared() > 0.01f ? Vector3.Normalize(way) : new Vector3(1f, 0f, 0f);
            var side = new Vector3(-way.Z, 0f, way.X);

            foreach (float offset in new[] { 0f, CloudSideOffset, -CloudSideOffset })
            {
                var cloudPosition = new Vector3(position.X + side.X * offset, position.Y, position.Z + side.Z * offset);
                float? height = onTerrain ? depot.Map.GetTerrainHeight(cloudPosition.X, cloudPosition.Z) : null;
                if (height.HasValue)
                    cloudPosition.Y = height.Value;

                depot.SummonFactory.Summon(cloudInfo, cloudPosition, new Vector3(0f, 0f, 0f), (map, guid, vector) =>
                {
                    improvement.CloudGuids.Add(guid);
                });
            }

            DateTime now = DateTime.UtcNow;
            improvement.CloudVisualAt = now + CloudVisualDelay;
            improvement.StructureAt   = now + CloudStructureDelay;
            improvement.CloudEndsAt   = now + CloudDuration;
        }

        /// <summary>
        /// Put up the structure of the improvement.
        /// </summary>
        private static void SpawnStructure(IWorldEntity depot, PathSettlerImprovementGroupEntry group, BuiltImprovement improvement)
        {
            if (!StructureCreatures.TryGetValue(group.Id, out (uint Creature, float X, float Z)[] creatures))
            {
                log.Warn($"The group {group.Id} has no structure.");
                return;
            }

            Vector3 position = GetStructurePosition(depot, group, out bool onTerrain);

            ICreatureInfoManager creatureInfoManager = LegacyServiceProvider.Provider.GetService<ICreatureInfoManager>();
            foreach ((uint creatureId, float offsetX, float offsetZ) in creatures)
            {
                ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(creatureId);
                if (creatureInfo == null)
                {
                    log.Warn($"The structure of the group {group.Id} has the unknown creature {creatureId}.");
                    continue;
                }

                var creaturePosition = new Vector3(position.X + offsetX, position.Y, position.Z + offsetZ);
                float? height = onTerrain ? depot.Map.GetTerrainHeight(creaturePosition.X, creaturePosition.Z) : null;
                if (height.HasValue)
                    creaturePosition.Y = height.Value;

                Vector3 rotation = new(creaturePosition.GetAngle(depot.Position), 0f, 0f);
                depot.SummonFactory.Summon(creatureInfo, creaturePosition, rotation, (map, guid, vector) =>
                {
                    improvement.StructureGuids.Add(guid);
                });
            }
        }
    }
}
