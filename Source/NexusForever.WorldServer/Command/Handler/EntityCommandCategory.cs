using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Map.Search;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Static;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.RBAC;
using NexusForever.Game.Static.Reputation;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Shared;
using NexusForever.WorldServer.Command.Context;
using NexusForever.WorldServer.Command.Convert;
using NexusForever.WorldServer.Command.Shared;

namespace NexusForever.WorldServer.Command.Handler
{
    [Command(Permission.Entity, "A collection of commands to modify and query information about an entity.", "entity")]
    [CommandTarget(typeof(IWorldEntity))]
    public class EntityCommandCategory : CommandCategory
    {
        [Command(Permission.EntityModify, "A collection of commands to modify an entity.", "modify")]
        public class EntityModifyCommandCategory : CommandCategory
        {
            [Command(Permission.EntityModifyDisplayInfo, "Modify the display info of the target entity.", "displayinfo")]
            public void HandleEntityModifyDisplayInfo(ICommandContext context,
                uint displayInfo)
            {
                Creature2DisplayInfoEntry entry = GameTableManager.Instance.Creature2DisplayInfo.GetEntry(displayInfo);
                if (displayInfo != 0 && entry == null)
                {
                    context.SendMessage($"Invalid display info id {displayInfo}!");
                    return;
                }

                context.GetTargetOrInvoker<IWorldEntity>().CreatureDisplayEntry = entry;
            }
        }

        [Command(Permission.EntitySummon, "Summon an entity.", "sum", "summon")]
        public void HandleEntityCreate(
            ICommandContext context,
            [Parameter("CreatureId of the entity to summon.")]
            uint creatureId,
            [Parameter("Temporary entities will be removed when the summoner is removed from map. Defaults to true.")]
            bool? temporary,
            [Parameter("Entity type of the entity to summon. Defaults to game table value if not supplied.", converter: typeof(EnumParameterConverter<EntityType>))]
            EntityType? entityType)
        {
            // TODO: replace with dependency injection once commands system is refactored
            var creatureInfoManager = LegacyServiceProvider.Provider.GetService<ICreatureInfoManager>();
            var entityFactory = LegacyServiceProvider.Provider.GetService<IEntityFactory>();

            ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(creatureId);
            if (creatureInfo == null)
            {
                context.SendMessage($"Invalid creature id {creatureId}!");
                return;
            }

            if (temporary ?? true)
                context.Invoker.SummonFactory.Summon(creatureInfo, entityType ?? creatureInfo.Entry.CreationTypeEnum, context.Invoker.Position, context.Invoker.Rotation);
            else
            {
                IWorldEntity entity = entityFactory.CreateWorldEntity(entityType ?? creatureInfo.Entry.CreationTypeEnum);
                entity.Initialise(creatureInfo);
                entity.AddToMap(context.Invoker.Map, context.Invoker.Position);
            }
        }

        [Command(Permission.EntityInfo, "Get information about the target entity.", "i", "info")]
        public void HandleEntityInfo(ICommandContext context)
        {
            IWorldEntity entity = context.GetTargetOrInvoker<IWorldEntity>();

            var builder = new StringBuilder();
            EntityUtility.BuildHeader(builder, entity, context.Language);

            builder.AppendLine($"XYZ: {entity.Position.X}, {entity.Position.Y}, {entity.Position.Z}");
            builder.AppendLine($"Rotation: {entity.Rotation.X}, {entity.Rotation.Y}, {entity.Rotation.Z}");
            builder.AppendLine($"HP: {entity.Health}/({entity.MaxHealth}) | Shield: {entity.Shield}/({entity.MaxShieldCapacity})");

            Disposition faction1Disposition = context.Invoker.GetDispositionTo(entity.Faction1);
            Disposition faction2Disposition = context.Invoker.GetDispositionTo(entity.Faction2);
            builder.AppendLine($"Disposition To Me: {entity.Faction1},{faction1Disposition}, {entity.Faction2},{faction2Disposition}");

            context.SendMessage(builder.ToString());
        }

        [Command(Permission.EntityProperties, "Get information about the properties for the target entity.", "p", "properties")]
        public void HandleEntityProperties(ICommandContext context)
        {
            IWorldEntity entity = context.GetTargetOrInvoker<IWorldEntity>();

            var builder = new StringBuilder();
            EntityUtility.BuildHeader(builder, entity, context.Language);

            var properties = entity.GetProperties().ToList();
            if (properties.Count == 0)
                builder.AppendLine("No properties found!");
            else
            {
                foreach (IPropertyValue value in properties.OrderBy(p => p.Property))
                    builder.AppendLine($"{value.Property} - Base: {value.BaseValue} - Value: {value.Value}");
            }

            context.SendMessage(builder.ToString());
        }

        [Command(Permission.EntityProperties, "Get information about the vitals for the target entity.", "v", "vitals")]
        public void HandleEntityVitals(ICommandContext context)
        {
            IWorldEntity entity = context.GetTargetOrInvoker<IWorldEntity>();

            var builder = new StringBuilder();
            EntityUtility.BuildHeader(builder, entity, context.Language);

            foreach (VitalEntry vital in GameTableManager.Instance.Vital.Entries)
                builder.AppendLine($"{(Vital)vital.Id} - {entity.GetVitalValue((Vital)vital.Id)}");

            context.SendMessage(builder.ToString());
        }

        [Command(Permission.EntityModify, "Set the stand state of every entity of a given creature id on your current map, to see what a state does to an active prop (State0 3, State1 4, State2 5).", "standstate")]
        public void HandleEntityStandState(ICommandContext context,
            [Parameter("Creature id of the entities to change.")]
            uint creatureId,
            [Parameter("Stand state as a number: 0 Stand, 3 State0, 4 State1, 5 State2 (see the StandState enum).")]
            uint state)
        {
            List<IWorldEntity> matches = context.Invoker.Map
                .Search(context.Invoker.Position, null, new SearchCheckCreatureId<IWorldEntity>(creatureId))
                .ToList();

            foreach (IWorldEntity entity in matches)
                entity.SetStandState((StandState)state);

            context.SendMessage($"Set the stand state of {matches.Count} entities with creature id {creatureId} to {(StandState)state}.");
        }

        [Command(Permission.EntityModify, "Move every entity of a given creature id on your current map to the supplied position, to tune where a unit has to stand (the position is not saved; in the Free mode the client gets 1.5708 more height than the position of the server). Without coordinates it only tells where they are.", "place")]
        public void HandleEntityPlace(ICommandContext context,
            [Parameter("Creature id of the entities to move.")]
            uint creatureId,
            [Parameter("X of the new position, or leave all three out to only list where the entities are.")]
            float? x,
            [Parameter("Y of the new position.")]
            float? y,
            [Parameter("Z of the new position.")]
            float? z)
        {
            List<IWorldEntity> matches = context.Invoker.Map
                .Search(context.Invoker.Position, null, new SearchCheckCreatureId<IWorldEntity>(creatureId))
                .ToList();

            foreach (IWorldEntity entity in matches)
            {
                if (x != null && y != null && z != null)
                    entity.MovementManager.SetPosition(new System.Numerics.Vector3(x.Value, y.Value, z.Value), false);

                System.Numerics.Vector3 position = entity.Position;
                context.SendMessage($"{entity.Guid}: creature {creatureId} at ({position.X:0.000}, {position.Y:0.000}, {position.Z:0.000}), mode {entity.MovementManager.GetMode()}.");
            }

            context.SendMessage($"{matches.Count} entities with creature id {creatureId}.");
        }

        [Command(Permission.EntityModify, "Set the movement mode of every entity of a given creature id on your current map (0 Walk, 1 Swim, 2 Slide, 3 Free), to tune where a unit stands (not saved).", "mode")]
        public void HandleEntityMode(ICommandContext context,
            [Parameter("Creature id of the entities to change.")]
            uint creatureId,
            [Parameter("Mode as a number: 0 Walk, 1 Swim, 2 Slide, 3 Free.")]
            uint mode)
        {
            List<IWorldEntity> matches = context.Invoker.Map
                .Search(context.Invoker.Position, null, new SearchCheckCreatureId<IWorldEntity>(creatureId))
                .ToList();

            foreach (IWorldEntity entity in matches)
                entity.MovementManager.SetMode((NexusForever.Game.Static.Entity.Movement.Command.Mode.ModeType)mode);

            context.SendMessage($"Set the mode of {matches.Count} entities with creature id {creatureId} to {(NexusForever.Game.Static.Entity.Movement.Command.Mode.ModeType)mode}.");
        }

        [Command(Permission.EntityInfo, "Tell where you are and how much of the ground under you is the plasma of the Radioactive Pools of the Everstar Grove (0 to 1, 0.5 or more exposes to the radiation), to check where the pools are.", "poolweight")]
        public void HandleEntityPoolWeight(ICommandContext context)
        {
            System.Numerics.Vector3 position = context.Invoker.Position;
            float weight = NexusForever.Game.Hazard.RadioactivePoolMap.GetWeight(position.X, position.Z);
            context.SendMessage($"Position ({position.X:0.0}, {position.Y:0.0}, {position.Z:0.0}), plasma weight {weight:0.00}, in a pool: {NexusForever.Game.Hazard.RadioactivePoolMap.IsInPool(position.X, position.Z)}.");
        }

        [Command(Permission.EntityInfo, "Tell the client that the target entity has the supplied Scientist scan information, to find what makes the scan icon show over it (327 is the Thrasher Fern's, that shows it): information id, ScanReward flags (1 reward for scan, 2 reward for raw scan, 4 spell buff for scan, 8 specimen survey, 16 loot) and 1 if it can be scanned, 0 if not.", "scaninfo")]
        public void HandleEntityScanInfo(ICommandContext context,
            [Parameter("PathScientistCreatureInfo id.")]
            uint infoId,
            [Parameter("ScanReward flags.")]
            uint rewardFlags,
            [Parameter("1 if the entity can be scanned.")]
            uint scannable)
        {
            IWorldEntity target = context.GetTargetOrInvoker<IWorldEntity>();
            if (context.Invoker is not IPlayer player)
                return;

            player.Session.EnqueueMessageEncrypted(new NexusForever.Network.World.Message.Model.PlayerPath.ServerPathScientistAddCreatureInfoToCreature
            {
                UnitId                      = target.Guid,
                PathScientistCreatureInfoId = infoId
            });
            player.Session.EnqueueMessageEncrypted(new NexusForever.Network.World.Message.Model.PlayerPath.ServerPathScientistUnitScanParameters
            {
                UnitId          = target.Guid,
                ScanRewardFlags = (NexusForever.Game.Static.PlayerPath.ScanReward)rewardFlags,
                IsScannable     = scannable != 0u
            });

            context.SendMessage($"Entity {target.Guid} sent with scan information {infoId}, flags {rewardFlags}, scannable {scannable}.");
        }

        [Command(Permission.EntityInfo, "Like scaninfo but for every entity of a creature id within 40 units of you, without having to select it (for the ones that cannot be selected): creature id, scan information id, ScanReward flags and 1 if they can be scanned.", "scaninfoall")]
        public void HandleEntityScanInfoAll(ICommandContext context,
            [Parameter("Creature id of the entities.")]
            uint creatureId,
            [Parameter("PathScientistCreatureInfo id.")]
            uint infoId,
            [Parameter("ScanReward flags.")]
            uint rewardFlags,
            [Parameter("1 if the entities can be scanned.")]
            uint scannable)
        {
            if (context.Invoker is not IPlayer player)
                return;

            List<IWorldEntity> entities = player.Map
                .Search(player.Position, 40f, new SearchCheckCreatureId<IWorldEntity>(creatureId))
                .Where(e => System.Numerics.Vector3.Distance(player.Position, e.Position) <= 40f)
                .ToList();

            foreach (IWorldEntity entity in entities)
            {
                player.Session.EnqueueMessageEncrypted(new NexusForever.Network.World.Message.Model.PlayerPath.ServerPathScientistAddCreatureInfoToCreature
                {
                    UnitId                      = entity.Guid,
                    PathScientistCreatureInfoId = infoId
                });
                player.Session.EnqueueMessageEncrypted(new NexusForever.Network.World.Message.Model.PlayerPath.ServerPathScientistUnitScanParameters
                {
                    UnitId          = entity.Guid,
                    ScanRewardFlags = (NexusForever.Game.Static.PlayerPath.ScanReward)rewardFlags,
                    IsScannable     = scannable != 0u
                });
            }

            context.SendMessage($"{entities.Count} entities with creature id {creatureId} sent with scan information {infoId}, flags {rewardFlags}, scannable {scannable}.");
        }

        [Command(Permission.EntityInfo, "List the entities around you (the 30 nearest), with whether your client has them: to find out whether an object that cannot be selected exists on the server and what it sends to the client.", "near")]
        public void HandleEntityNear(ICommandContext context,
            [Parameter("Radius to search, in units.")]
            float radius)
        {
            if (context.Invoker is not IPlayer player)
                return;

            var check = new NexusForever.Game.Map.Search.SearchCheckRange<IWorldEntity>();
            check.Initialise(player.Position, radius);

            List<IWorldEntity> entities = player.Map
                .Search(player.Position, radius, check)
                .OrderBy(e => System.Numerics.Vector3.Distance(player.Position, e.Position))
                .Take(30)
                .ToList();

            foreach (IWorldEntity entity in entities)
            {
                string name = GameTableManager.Instance.TextEnglish.GetEntry(entity.CreatureInfo?.Entry?.LocalizedTextIdName ?? 0u) ?? "";
                bool visible = player.GetVisible<IWorldEntity>(entity.Guid) != null;
                context.SendMessage($"{entity.Guid}: creature {entity.CreatureId} '{name}' {entity.Type} at {System.Numerics.Vector3.Distance(player.Position, entity.Position):0.0}, zone {entity.Zone?.Id}, client has it: {visible}, stand state {entity.GetStatEnum<StandState>(Stat.StandState)}");
            }

            context.SendMessage($"{entities.Count} entities within {radius} units.");
        }

        [Command(Permission.EntityModify, "Despawn every entity of a given creature id on your current map. Useful for clearing entities left behind by a data/script bug.", "despawn")]
        public void HandleEntityDespawn(ICommandContext context,
            [Parameter("Creature id of the entities to despawn.")]
            uint creatureId)
        {
            List<IWorldEntity> matches = context.Invoker.Map
                .Search(context.Invoker.Position, null, new SearchCheckCreatureId<IWorldEntity>(creatureId))
                .ToList();

            foreach (IWorldEntity entity in matches)
                entity.RemoveFromMap();

            context.SendMessage($"Despawned {matches.Count} entities with creature id {creatureId} from map {context.Invoker.Map.Entry.Id}.");
        }

        [Command(Permission.EntityModify, "Spawn a temporary entity of the given creature id at your position. Not backed by a database row - stats/properties come from the creature's CreatureInfoStat/CreatureInfoProperty defaults if any exist, and no entity_script attached to a specific placement will run. EntitySummonFactory doesn't set a DisplayInfo (fine for self-modelled creatures like mobs/pets), so props whose visible model comes purely from a placement's DisplayInfo column will spawn invisible unless one is supplied here.", "spawn")]
        public void HandleEntitySpawn(ICommandContext context,
            [Parameter("Creature id of the entity to spawn.")]
            uint creatureId,
            [Parameter("Optional DisplayInfo id to force, for creatures whose model doesn't come from Creature2 alone (eg. most decorative props).")]
            uint? displayInfo)
        {
            // TODO: replace with dependency injection once commands system is refactored
            ICreatureInfo creatureInfo = LegacyServiceProvider.Provider.GetService<ICreatureInfoManager>().GetCreatureInfo(creatureId);
            if (creatureInfo == null)
            {
                context.SendMessage($"Invalid creature id {creatureId}!");
                return;
            }

            Creature2DisplayInfoEntry displayInfoEntry = null;
            if (displayInfo != null)
            {
                displayInfoEntry = GameTableManager.Instance.Creature2DisplayInfo.GetEntry(displayInfo.Value);
                if (displayInfoEntry == null)
                {
                    context.SendMessage($"Invalid display info id {displayInfo}!");
                    return;
                }
            }

            IWorldEntity invoker = context.Invoker;
            IWorldEntity entity = invoker.SummonFactory.Summon(creatureInfo, invoker.Position, invoker.Rotation);
            if (entity == null)
            {
                context.SendMessage($"Failed to spawn creature id {creatureId}.");
                return;
            }

            if (displayInfoEntry != null)
                entity.CreatureDisplayEntry = displayInfoEntry;

            // AddToMap only enqueues the add - it's processed on the map's next tick, so entity.Guid isn't
            // assigned yet at this point.
            context.SendMessage($"Spawn of creature id {creatureId} queued at your position.");
        }

        // creature ids placed by Instance/Expedition/Evil from the Ether.sql (world 3404) - kept in sync with
        // that file's own cleanup DELETE. Stray copies of these can end up bound to the wrong map due to an
        // outstanding data/script bug, showing up as floating monsters and "ally" NPCs in unrelated zones.
        private static readonly uint[] evilFromTheEtherCreatureIds =
        {
            70992, 70999, 71789, 71790, 71792, 71003, 71283, 71322, 71323, 71266, 71371, 71328, 71074, 71066,
            71068, 71040, 71042, 72158, 72084, 71287, 71285, 71286, 71311, 71374, 71375, 71331, 71332, 71468,
            71469, 71466, 71467, 71025, 71621, 71265, 71630, 71631, 71224, 71628, 71148, 71152, 71158, 71132,
            71133, 71153, 71154, 71159, 71014, 71329, 71849, 71881, 72086, 72096, 71221, 71228, 71134, 71832,
            71037, 72104, 71234, 71997, 71998, 71999, 72000, 75328, 75329, 75330, 75331, 75332
        };

        [Command(Permission.EntityModify, "Despawn every entity from the \"Evil from the Ether\" expedition cast (world 3404) found on your current map. Cleans up strays caused by an outstanding data/script bug.", "despawnstrayether")]
        public void HandleEntityDespawnStrayEther(ICommandContext context)
        {
            if (context.Invoker.Map.Entry.Id == 3404)
            {
                context.SendMessage("Refusing to run on world 3404 - that's this expedition's actual home, not a stray location.");
                return;
            }

            int total = 0;
            foreach (uint creatureId in evilFromTheEtherCreatureIds)
            {
                List<IWorldEntity> matches = context.Invoker.Map
                    .Search(context.Invoker.Position, null, new SearchCheckCreatureId<IWorldEntity>(creatureId))
                    .ToList();

                foreach (IWorldEntity entity in matches)
                    entity.RemoveFromMap();

                total += matches.Count;
            }

            context.SendMessage($"Despawned {total} \"Evil from the Ether\" entities from map {context.Invoker.Map.Entry.Id}.");
        }

        [Command(Permission.EntityThreat, "A collection of commands to modify threat for this entity.", "threat")]
        public class EntityThreatCommandCategory : EntityCommandCategory
        {
            [Command(Permission.EntityThreatAdjust, "Adjust threat between the target and yourself.", "a", "adjust")]
            public void HandleEntityThreatAdjust(ICommandContext context,
                [Parameter("Amount to adjust by. This can be a negative or positive number.")]
                int threat)
            {
                IWorldEntity entity = context.GetTargetOrInvoker<IWorldEntity>();
                if (entity == context.Invoker)
                {
                    context.SendMessage($"You must have a target other than yourself.");
                    return;
                }

                if (!(entity is IUnitEntity unit))
                {
                    context.SendMessage($"Only entities of a Unit type can have threat.");
                    return;
                }

                unit.ThreatManager.UpdateThreat(context.Invoker as IUnitEntity, threat);
            }

            [Command(Permission.EntityThreatList, "Prints the target's threat list.", "l", "list")]
            public void HandleEntityThreatList(ICommandContext context)
            {
                IWorldEntity entity = context.GetTargetOrInvoker<IWorldEntity>();

                if (!(entity is IUnitEntity unit))
                {
                    context.SendMessage($"Only entities of a Unit type can have threat.");
                    return;
                }

                var builder = new StringBuilder();
                EntityUtility.BuildHeader(builder, unit, context.Language);
                builder.AppendLine("=============================");
                builder.AppendLine("# | GUID | Name | Threat");
                builder.AppendLine("-----------------------------");

                int i = 1;
                List<IHostileEntity> hostiles = unit.ThreatManager.ToList();
                if (hostiles.Count == 0u)
                    builder.AppendLine("No threat targets.");

                foreach (IHostileEntity hostile in hostiles)
                {
                    IUnitEntity hostileEntity = entity.GetVisible<IUnitEntity>(hostile.HatedUnitId);
                    builder.AppendLine($"{i++} | ({hostileEntity.Guid}) | {EntityUtility.GetName(hostileEntity, Language.English)} | {hostile.Threat}");
                }

                context.SendMessage(builder.ToString());
            }

            [Command(Permission.EntityThreatClear, "Clears the target's threat list.", "c", "clear")]
            public void HandleEntityThreatClear(ICommandContext context)
            {
                IWorldEntity entity = context.GetTargetOrInvoker<IWorldEntity>();

                if (!(entity is IUnitEntity unit))
                {
                    context.SendMessage($"Only entities of a Unit type can have threat.");
                    return;
                }

                unit.ThreatManager.ClearThreatList();
            }

            [Command(Permission.EntityThreatRemove, "Remove an entity from the target's threat list.", "r", "remove")]
            public void HandleEntityThreatRemove(ICommandContext context,
                [Parameter("UnitId of the Entity to remove from the Target. Ommitting this defaults to you being the target.")]
                uint? unitId)
            {
                IWorldEntity entity = context.GetTargetOrInvoker<IWorldEntity>();

                if (!(entity is IUnitEntity unit))
                {
                    context.SendMessage($"Only entities of a Unit type can have threat.");
                    return;
                }

                unitId ??= context.Invoker.Guid;

                if (unit.Guid == unitId)
                {
                    if (unit.Guid == context.Invoker.Guid)
                        context.SendMessage($"You must have a target other than yourself.");
                    else
                        context.SendMessage($"You cannot remove a target from its own threat list.");
                    return;
                }

                unit.ThreatManager.RemoveHostile((uint)unitId);
            }
        }
    }
}
