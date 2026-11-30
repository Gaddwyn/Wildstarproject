using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Crafting;
using NexusForever.Game.Static.Entity;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Shared;
using NetworkItem = NexusForever.Network.World.Message.Model.Shared.Item;

namespace NexusForever.Game.Entity
{
    public class Item : IItem
    {
        /// <summary>
        /// Determines which fields need saving for <see cref="IItem"/> when being saved to the database.
        /// </summary>
        [Flags]
        public enum ItemSaveMask
        {
            None               = 0x0000,
            Create             = 0x0001,
            Delete             = 0x0002,
            CharacterId        = 0x0004,
            Location           = 0x0008,
            BagIndex           = 0x0010,
            StackCount         = 0x0020,
            Charges            = 0x0040,
            Durability         = 0x0080,
            ExpirationTimeLeft = 0x0100
        }

        public uint Id => Info?.Id ?? SpellEntry.Id;
        public IItemInfo Info { get; }
        public Spell4BaseEntry SpellEntry { get; }
        public ulong Guid { get; }

        public ulong? CharacterId
        {
            get => characterId;
            set
            {
                characterId = value;
                saveMask |= ItemSaveMask.CharacterId;
            }
        }

        private ulong? characterId;

        public InventoryLocation Location
        {
            get => location;
            set
            {
                location = value;
                saveMask |= ItemSaveMask.Location;
            }
        }

        private InventoryLocation location;

        public InventoryLocation PreviousLocation { get; set; }

        public uint BagIndex
        {
            get => bagIndex;
            set
            {
                bagIndex = value;
                saveMask |= ItemSaveMask.BagIndex;
            }
        }

        private uint bagIndex;

        public uint PreviousBagIndex { get; set; }

        public uint StackCount
        {
            get => stackCount;
            set
            {
                if (value > Info.Entry.MaxStackCount)
                    throw new ArgumentOutOfRangeException();

                stackCount = value;
                saveMask |= ItemSaveMask.StackCount;
            }
        }

        private uint stackCount;

        public uint Charges
        {
            get => charges;
            set
            {
                if (value > Info.Entry.MaxCharges)
                    throw new ArgumentOutOfRangeException();

                charges = value;
                saveMask |= ItemSaveMask.Charges;
            }
        }

        private uint charges;

        public float Durability
        {
            get => durability;
            set
            {
                if (Durability > 1.0f)
                    throw new ArgumentOutOfRangeException();

                durability = value;
                saveMask |= ItemSaveMask.Durability;
            }
        }

        private float durability;

        public uint ExpirationTimeLeft
        {
            get => expirationTimeLeft;
            set
            {
                expirationTimeLeft = value;
                saveMask |= ItemSaveMask.ExpirationTimeLeft;
            }
        }

        private uint expirationTimeLeft;

        /// <summary>
        /// Returns if <see cref="IItem"/> is enqueued to be saved to the database.
        /// </summary>
        public bool PendingCreate => (saveMask & ItemSaveMask.Create) != 0;

        public bool PendingDelete => (saveMask & ItemSaveMask.Delete) != 0;

        private ItemSaveMask saveMask;

        public Dictionary<Property, float> InnateProperties { get; private set; } = new Dictionary<Property, float>();

        private readonly Dictionary<uint, (RuneType Type, uint RuneItem2Id)> runeSlots = new();
        private readonly HashSet<uint> dirtyRuneSlots = new();
        private readonly HashSet<uint> existingRuneSlotRows = new();
        private uint definedRuneSlotCount;

        public uint RuneSlotCount => (uint)runeSlots.Count;

        public uint MaxRuneSlots
        {
            get
            {
                ItemRuneInstanceEntry entry = Info != null
                    ? GameTableManager.Instance.ItemRuneInstance.GetEntry(Info.Entry.ItemRuneInstanceId)
                    : null;
                return entry?.SocketCountMax ?? 0u;
            }
        }

        /// <summary>
        /// Create a new <see cref="IItem"/> from an existing database model.
        /// </summary>
        public Item(ItemModel model)
        {
            Guid             = model.Id;
            characterId      = model.OwnerId;
            location         = InventoryLocation.None;
            PreviousLocation = InventoryLocation.None;
            bagIndex         = 0u;
            PreviousBagIndex = 0u;
            stackCount       = model.StackCount;
            charges          = model.Charges;
            durability       = model.Durability;

            if ((InventoryLocation)model.Location != InventoryLocation.Ability)
                Info = ItemManager.Instance.GetItemInfo(model.ItemId);
            else
                SpellEntry = GameTableManager.Instance.Spell4Base.GetEntry(model.ItemId);

            InitialiseRuneSlots(model.RuneSlots);

            saveMask = ItemSaveMask.None;

            // the items that were created before the charges were set (see the constructor below) are saved with none
            if (Info != null && charges == 0u && Info.Entry.MaxCharges > 0u)
            {
                charges   = Info.Entry.MaxCharges;
                saveMask |= ItemSaveMask.Charges;
            }
        }

        /// <summary>
        /// Create a new <see cref="IItem"/> from an <see cref="IItemInfo"/> template.
        /// </summary>
        public Item(ulong? owner, IItemInfo info, uint count = 1u, uint initialCharges = 0)
        {
            Guid             = ItemManager.Instance.NextItemId;
            characterId      = owner;
            location         = InventoryLocation.None;
            PreviousLocation = InventoryLocation.None;
            bagIndex         = 0u;
            stackCount       = count;
            durability       = 1.0f;
            Info             = info;

            // an item with charges starts with all of them: the loot, the vendors, the rewards and the crafting all create items with none (0), and the client
            // refuses to use a consumable that has no charge ("Insufficient charges"): the Medishots and the rations have 1 charge and a stack of 50 or 99.
            // An item with no charge left is deleted when it is used, so 0 is never a state that an item is meant to be created in.
            charges          = initialCharges == 0u ? info.Entry.MaxCharges : initialCharges;

            InitialiseRuneSlots();

            saveMask         = ItemSaveMask.Create;
        }

        /// <summary>
        /// Create a new <see cref="IItem"/> from a <see cref="Spell4BaseEntry"/> template.
        /// </summary>
        public Item(ulong owner, Spell4BaseEntry entry, uint count = 1u)
        {
            Guid             = ItemManager.Instance.NextItemId;
            characterId      = owner;
            location         = InventoryLocation.None;
            PreviousLocation = InventoryLocation.None;
            bagIndex         = 0u;
            PreviousBagIndex = 0u;
            stackCount       = count;
            charges          = 0u;
            durability       = 0.0f;
            SpellEntry       = entry;

            InitialiseRuneSlots();

            saveMask         = ItemSaveMask.Create;
        }

        private void InitialiseRuneSlots(IEnumerable<ItemRuneSlotModel> savedSlots = null)
        {
            ItemRuneInstanceEntry runeInstanceEntry = Info != null
                ? GameTableManager.Instance.ItemRuneInstance.GetEntry(Info.Entry.ItemRuneInstanceId)
                : null;

            if (runeInstanceEntry != null)
            {
                definedRuneSlotCount = runeInstanceEntry.DefinedSocketCount;
                uint[] definedTypes =
                {
                    runeInstanceEntry.DefinedSocketType00, runeInstanceEntry.DefinedSocketType01,
                    runeInstanceEntry.DefinedSocketType02, runeInstanceEntry.DefinedSocketType03,
                    runeInstanceEntry.DefinedSocketType04, runeInstanceEntry.DefinedSocketType05,
                    runeInstanceEntry.DefinedSocketType06, runeInstanceEntry.DefinedSocketType07
                };

                for (uint i = 0; i < definedRuneSlotCount && i < definedTypes.Length; i++)
                    runeSlots[i] = ((RuneType)definedTypes[i], 0u);
            }

            if (savedSlots == null)
                return;

            // saved rows override the defined-slot defaults above (eg. a rune installed in a defined slot)
            // and additionally carry any dynamically-unlocked slots (index >= definedRuneSlotCount), whose
            // rolled type only exists in the database, not in Item2/ItemRuneInstance
            foreach (ItemRuneSlotModel slotModel in savedSlots)
            {
                runeSlots[slotModel.SlotIndex] = ((RuneType)slotModel.RuneType, slotModel.RuneItem2Id);
                existingRuneSlotRows.Add(slotModel.SlotIndex);
            }
        }

        /// <summary>
        /// Returns the <see cref="RuneType"/> of the supplied slot, or null if that slot isn't unlocked.
        /// </summary>
        public RuneType? GetRuneSlotType(uint slotIndex)
        {
            return runeSlots.TryGetValue(slotIndex, out (RuneType Type, uint RuneItem2Id) slot) ? slot.Type : null;
        }

        /// <summary>
        /// Returns the Item2Id of the rune installed in the supplied slot, or 0 if empty/not unlocked.
        /// </summary>
        public uint GetRuneSlotItem(uint slotIndex)
        {
            return runeSlots.TryGetValue(slotIndex, out (RuneType Type, uint RuneItem2Id) slot) ? slot.RuneItem2Id : 0u;
        }

        /// <summary>
        /// Unlock a new rune slot of the supplied <see cref="RuneType"/>. Returns false if already at
        /// <see cref="MaxRuneSlots"/>.
        /// </summary>
        public bool AddRuneSlot(RuneType type)
        {
            // slots are unlocked contiguously starting from 0, so the next free index is simply the current count
            uint nextIndex = (uint)runeSlots.Count;
            if (nextIndex >= MaxRuneSlots)
                return false;

            runeSlots[nextIndex] = (type, 0u);
            dirtyRuneSlots.Add(nextIndex);
            return true;
        }

        /// <summary>
        /// Reroll the <see cref="RuneType"/> of an existing, empty, dynamically-added rune slot. Returns false
        /// if the slot doesn't exist, is a pre-defined slot, or already has a rune installed.
        /// </summary>
        public bool RerollRuneSlot(uint slotIndex, RuneType type)
        {
            if (slotIndex < definedRuneSlotCount)
                return false;

            if (!runeSlots.TryGetValue(slotIndex, out (RuneType Type, uint RuneItem2Id) slot))
                return false;

            if (slot.RuneItem2Id != 0u)
                return false;

            runeSlots[slotIndex] = (type, 0u);
            dirtyRuneSlots.Add(slotIndex);
            return true;
        }

        /// <summary>
        /// Install (or clear, with itemId 0) a rune into an existing slot. Returns false if the slot doesn't exist.
        /// </summary>
        public bool SetRuneSlotItem(uint slotIndex, uint runeItem2Id)
        {
            if (!runeSlots.TryGetValue(slotIndex, out (RuneType Type, uint RuneItem2Id) slot))
                return false;

            runeSlots[slotIndex] = (slot.Type, runeItem2Id);
            dirtyRuneSlots.Add(slotIndex);
            return true;
        }

        /// <summary>
        /// Enqueue <see cref="IItem"/> to be deleted from the database.
        /// </summary>
        public void EnqueueDelete(bool state)
        {
            saveMask = ItemSaveMask.Delete;
        }

        public void Save(CharacterContext context)
        {
            if (saveMask == ItemSaveMask.None)
                return;

            if ((saveMask & ItemSaveMask.Create) != 0)
            {
                // item doesn't exist in database, all information must be saved
                context.Add(new ItemModel
                {
                    Id                 = Guid,
                    OwnerId            = CharacterId,
                    ItemId             = Id,
                    Location           = (ushort)Location,
                    BagIndex           = BagIndex,
                    StackCount         = StackCount,
                    Charges            = Charges,
                    Durability         = Durability,
                    ExpirationTimeLeft = ExpirationTimeLeft
                });
            }
            else if ((saveMask & ItemSaveMask.Delete) != 0)
            {
                var model = new ItemModel
                {
                    Id = Guid,
                };

                context.Entry(model).State = EntityState.Deleted;
            }
            else
            {
                // item already exists in database, save only data that has been modified
                var model = new ItemModel
                {
                    Id = Guid
                };

                // could probably clean this up with reflection, works for the time being
                EntityEntry<ItemModel> entity = context.Attach(model);
                if ((saveMask & ItemSaveMask.CharacterId) != 0)
                {
                    model.OwnerId = CharacterId;
                    entity.Property(p => p.OwnerId).IsModified = true;
                }
                if ((saveMask & ItemSaveMask.Location) != 0)
                {
                    model.Location = (ushort)Location;
                    entity.Property(p => p.Location).IsModified = true;
                }
                if ((saveMask & ItemSaveMask.BagIndex) != 0)
                {
                    model.BagIndex = BagIndex;
                    entity.Property(p => p.BagIndex).IsModified = true;
                }
                if ((saveMask & ItemSaveMask.StackCount) != 0)
                {
                    model.StackCount = StackCount;
                    entity.Property(p => p.StackCount).IsModified = true;
                }
                if ((saveMask & ItemSaveMask.Charges) != 0)
                {
                    model.Charges = Charges;
                    entity.Property(p => p.Charges).IsModified = true;
                }
                if ((saveMask & ItemSaveMask.Durability) != 0)
                {
                    model.Durability = Durability;
                    entity.Property(p => p.Durability).IsModified = true;
                }
                if ((saveMask & ItemSaveMask.ExpirationTimeLeft) != 0)
                {
                    model.ExpirationTimeLeft = ExpirationTimeLeft;
                    entity.Property(p => p.ExpirationTimeLeft).IsModified = true;
                }
            }

            // the item_rune_slot rows cascade-delete with their parent item, no need to touch them separately
            // when this item itself is being deleted
            if ((saveMask & ItemSaveMask.Delete) == 0)
                SaveRuneSlots(context);

            saveMask = ItemSaveMask.None;
        }

        private void SaveRuneSlots(CharacterContext context)
        {
            foreach (uint slotIndex in dirtyRuneSlots)
            {
                bool hadRow = existingRuneSlotRows.Contains(slotIndex);
                bool haveSlot = runeSlots.TryGetValue(slotIndex, out (RuneType Type, uint RuneItem2Id) slot);
                bool shouldHaveRow = haveSlot && (slotIndex >= definedRuneSlotCount || slot.RuneItem2Id != 0u);

                if (!shouldHaveRow)
                {
                    if (hadRow)
                    {
                        var model = new ItemRuneSlotModel { ItemId = Guid, SlotIndex = slotIndex };
                        context.Entry(model).State = EntityState.Deleted;
                        existingRuneSlotRows.Remove(slotIndex);
                    }
                }
                else if (hadRow)
                {
                    var model = new ItemRuneSlotModel { ItemId = Guid, SlotIndex = slotIndex };
                    EntityEntry<ItemRuneSlotModel> entity = context.Attach(model);
                    model.RuneType = (byte)slot.Type;
                    entity.Property(p => p.RuneType).IsModified = true;
                    model.RuneItem2Id = slot.RuneItem2Id;
                    entity.Property(p => p.RuneItem2Id).IsModified = true;
                }
                else
                {
                    context.Add(new ItemRuneSlotModel
                    {
                        ItemId      = Guid,
                        SlotIndex   = slotIndex,
                        RuneType    = (byte)slot.Type,
                        RuneItem2Id = slot.RuneItem2Id
                    });
                    existingRuneSlotRows.Add(slotIndex);
                }
            }

            dirtyRuneSlots.Clear();
        }

        /// <summary>
        /// Return a network representation of the current <see cref="IItem"/> for use in a item related packet.
        /// </summary>
        public NetworkItem Build()
        {
            var networkItem = new NetworkItem
            {
                Guid         = Guid,
                ItemId       = Id,
                LocationData = new ItemLocation
                {
                    Location = Location,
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

            return networkItem;
        }

        /// <summary>
        /// Returns the <see cref="CurrencyType"/> this <see cref="IItem"/> sells for at a vendor.
        /// </summary>
        public CurrencyType GetVendorSellCurrency(byte index)
        {
            return Info.GetVendorSellCurrency(index);
        }

        /// <summary>
        /// Returns the amount of <see cref="CurrencyType"/> this <see cref="IItem"/> sells for at a vendor.
        /// </summary>
        public uint GetVendorSellAmount(byte index)
        {
            // TODO: Rawaho was lazy and didn't finish this
            // GameFormulaEntry entry = GameTableManager.Instance.GameFormula.GetEntry(559);
            // uint cost = Entry.PowerLevel * entry.Dataint01;

            // TODO: Add calculations for Runes or other things that would increase worth amount.
            return Info.GetVendorSellAmount(index);
        }
    }
}
