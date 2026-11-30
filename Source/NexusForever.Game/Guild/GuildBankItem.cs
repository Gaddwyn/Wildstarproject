using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Game.Static.Entity;
using NetworkItem = NexusForever.Network.World.Message.Model.Shared.Item;

namespace NexusForever.Game.Guild
{
    public class GuildBankItem : IGuildBankItem
    {
        [Flags]
        public enum GuildBankItemSaveMask
        {
            None       = 0x0000,
            Create     = 0x0001,
            Delete     = 0x0002,
            BagIndex   = 0x0004,
            StackCount = 0x0008
        }

        public ulong Guid { get; }
        public ulong GuildId { get; }
        public byte TabIndex { get; }
        public uint ItemId { get; }
        public uint Charges { get; }
        public float Durability { get; }

        public uint BagIndex
        {
            get => bagIndex;
            set
            {
                bagIndex = value;
                saveMask |= GuildBankItemSaveMask.BagIndex;
            }
        }
        private uint bagIndex;

        public uint StackCount
        {
            get => stackCount;
            set
            {
                stackCount = value;
                saveMask |= GuildBankItemSaveMask.StackCount;
            }
        }
        private uint stackCount;

        public bool PendingCreate => (saveMask & GuildBankItemSaveMask.Create) != 0;
        public bool PendingDelete => (saveMask & GuildBankItemSaveMask.Delete) != 0;

        private GuildBankItemSaveMask saveMask;

        /// <summary>
        /// Create a new <see cref="IGuildBankItem"/> from an existing database model.
        /// </summary>
        public GuildBankItem(GuildBankItemModel model)
        {
            Guid       = model.Id;
            GuildId    = model.GuildId;
            TabIndex   = model.TabIndex;
            bagIndex   = model.BagIndex;
            ItemId     = model.ItemId;
            stackCount = model.StackCount;
            Charges    = model.Charges;
            Durability = model.Durability;

            saveMask = GuildBankItemSaveMask.None;
        }

        /// <summary>
        /// Create a new <see cref="IGuildBankItem"/>.
        /// </summary>
        public GuildBankItem(ulong guid, ulong guildId, byte tabIndex, uint bagIndex, uint itemId, uint stackCount, uint charges, float durability)
        {
            Guid            = guid;
            GuildId         = guildId;
            TabIndex        = tabIndex;
            this.bagIndex   = bagIndex;
            ItemId          = itemId;
            this.stackCount = stackCount;
            Charges         = charges;
            Durability      = durability;

            saveMask = GuildBankItemSaveMask.Create;
        }

        public void EnqueueDelete()
        {
            saveMask = GuildBankItemSaveMask.Delete;
        }

        public void Save(CharacterContext context)
        {
            if (saveMask == GuildBankItemSaveMask.None)
                return;

            if ((saveMask & GuildBankItemSaveMask.Create) != 0)
            {
                context.Add(new GuildBankItemModel
                {
                    Id         = Guid,
                    GuildId    = GuildId,
                    TabIndex   = TabIndex,
                    BagIndex   = BagIndex,
                    ItemId     = ItemId,
                    StackCount = StackCount,
                    Charges    = Charges,
                    Durability = Durability
                });
            }
            else if ((saveMask & GuildBankItemSaveMask.Delete) != 0)
            {
                var model = new GuildBankItemModel
                {
                    Id = Guid
                };

                context.Entry(model).State = EntityState.Deleted;
            }
            else
            {
                var model = new GuildBankItemModel
                {
                    Id = Guid
                };

                EntityEntry<GuildBankItemModel> entity = context.Attach(model);
                if ((saveMask & GuildBankItemSaveMask.BagIndex) != 0)
                {
                    model.BagIndex = BagIndex;
                    entity.Property(p => p.BagIndex).IsModified = true;
                }

                if ((saveMask & GuildBankItemSaveMask.StackCount) != 0)
                {
                    model.StackCount = StackCount;
                    entity.Property(p => p.StackCount).IsModified = true;
                }
            }

            saveMask = GuildBankItemSaveMask.None;
        }

        public NetworkItem Build()
        {
            return new NetworkItem
            {
                Guid         = Guid,
                ItemId       = ItemId,
                LocationData = new Network.World.Message.Model.Shared.ItemLocation
                {
                    Location = (InventoryLocation)(100 + TabIndex),
                    BagIndex = BagIndex
                },
                StackCount = StackCount,
                Charges    = Charges,
                Durability = Durability,
                Unknown58  = new NetworkItem.UnknownStructure[2]
                {
                    new NetworkItem.UnknownStructure(),
                    new NetworkItem.UnknownStructure()
                }
            };
        }
    }
}
