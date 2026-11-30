using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Entity.Movement;
using NexusForever.Game.Abstract.Loot;
using NexusForever.Game.Loot;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Loot;
using NexusForever.Game.Static.Quest;
using NexusForever.GameTable;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Entity.Model;
using NexusForever.Network.World.Message.Model.Loot;
using NexusForever.Network.World.Message.Static;
using NexusForever.Script;

namespace NexusForever.Game.Entity
{
    public class HarvestUnitEntity : WorldEntity, IHarvestUnitEntity
    {
        public override EntityType Type => EntityType.HarvestUnit;

        public uint? TradeskillHarvestingInfoId { get; private set; }

        #region Dependency Injection

        public HarvestUnitEntity(IMovementManager movementManager,
            IEntitySummonFactory entitySummonFactory)
            : base(movementManager, entitySummonFactory)
        {
        }

        #endregion

        public override void Initialise(ICreatureInfo creatureInfo, EntityModel model)
        {
            base.Initialise(creatureInfo, model);

            if (CreatureInfo.Entry.TradeskillHarvestingInfoId > 0)
                TradeskillHarvestingInfoId = CreatureInfo.Entry.TradeskillHarvestingInfoId;
        }

        /// <summary>
        /// Every harvest node placement gets the generic gather handler (or standalone, if no named script is
        /// configured for it) since gathering is intrinsic to this entity type, not opt-in per creature.
        /// </summary>
        protected override void InitialiseScriptCollection(List<string> names)
        {
            if (names == null || names.Count == 0)
                names = ["HarvestNodeEntityScript"];

            base.InitialiseScriptCollection(names);
        }

        protected override IEntityModel BuildEntityModel()
        {
            return new HarvestUnitEntityModel
            {
                CreatureId = CreatureId
            };
        }

        /// <summary>
        /// Roll and grant this node's loot directly to <paramref name="player"/>.
        /// </summary>
        public bool HarvestGrant(IPlayer player)
        {
            // the loot that did not fit in the inventory was lost, and the node used up
            if (player.Inventory.GetInventorySlotsRemaining(InventoryLocation.Inventory) == 0u)
            {
                player.SendGenericError(GenericError.ItemInventoryFull);
                return false;
            }

            foreach (ILootDrop drop in GlobalLootManager.Instance.GenerateLoot(CreatureId))
            {
                uint notGranted = drop.Type switch
                {
                    LootItemType.Cash => Grant(player, drop),
                    LootItemType.StaticItem => player.Inventory.ItemCreate(InventoryLocation.Inventory, drop.ItemId, drop.Amount, ItemUpdateReason.Loot),
                    _ => 0u // non-item drop types (spells, virtual collect) don't make sense off a resource node
                };

                if (notGranted > 0u)
                    continue;

                player.Session.EnqueueMessageEncrypted(new ServerLootGrant
                {
                    OwnerUnitId  = Guid,
                    LooterUnitId = player.Guid,
                    LootItem     = new LootItem
                    {
                        LootUnitId     = Guid,
                        Type           = drop.Type,
                        ItemId         = drop.ItemId,
                        Amount         = drop.Amount,
                        CanLoot        = true,
                        ItemQuality2Id = drop.Type == LootItemType.StaticItem
                            ? GameTableManager.Instance.Item.GetEntry(drop.ItemId)?.ItemQualityId ?? 0u
                            : 0u
                    }
                });
            }

            player.QuestManager.ObjectiveUpdate(QuestObjectiveType.GatheResource, CreatureId, 1u);
            return true;
        }

        private static uint Grant(IPlayer player, ILootDrop drop)
        {
            player.CurrencyManager.CurrencyAddAmount((CurrencyType)drop.ItemId, drop.Amount, true);
            return 0u;
        }
    }
}
