using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Game.Entity;

namespace NexusForever.Game.Guild
{
    public class GuildBank : IGuildBank
    {
        // TODO: unconfirmed against authentic client data
        public const uint SlotsPerTab = 24u;

        public byte TabCount => 10;

        public ulong Money { get; private set; }
        public bool IsMoneyDirty { get; private set; }

        private readonly ulong guildId;
        private readonly string[] tabNames = new string[10];
        private readonly HashSet<byte> tabsWithRow = new();
        private readonly HashSet<byte> dirtyTabs = new();

        private readonly Dictionary<ulong, IGuildBankItem> items = new();
        private readonly List<IGuildBankItem> removedItems = new();

        public GuildBank(ulong guildId)
        {
            this.guildId = guildId;

            for (byte i = 0; i < tabNames.Length; i++)
                tabNames[i] = $"Bank Tab {i + 1}"; // TODO: confirm authentic default tab name
        }

        /// <summary>
        /// Populate this <see cref="IGuildBank"/> from an existing database model.
        /// </summary>
        public void Initialise(GuildModel model)
        {
            Money = model.GuildData?.BankMoney ?? 0ul;

            foreach (GuildBankTabModel tabModel in model.GuildBankTab)
            {
                tabNames[tabModel.TabIndex] = tabModel.Name;
                tabsWithRow.Add(tabModel.TabIndex);
            }

            foreach (GuildBankItemModel itemModel in model.GuildBankItem)
                items.Add(itemModel.Id, new GuildBankItem(itemModel));
        }

        public string GetTabName(byte tabIndex)
        {
            return IsValidTab(tabIndex) ? tabNames[tabIndex] : null;
        }

        public void RenameTab(byte tabIndex, string name)
        {
            if (!IsValidTab(tabIndex))
                return;

            tabNames[tabIndex] = name;
            dirtyTabs.Add(tabIndex);
        }

        public void DepositMoney(ulong amount)
        {
            if (amount == 0ul)
                return;

            Money += amount;
            IsMoneyDirty = true;
        }

        public bool TryWithdrawMoney(ulong amount)
        {
            if (amount == 0ul)
                return true;

            if (amount > Money)
                return false;

            Money -= amount;
            IsMoneyDirty = true;
            return true;
        }

        public void ClearMoneyDirty()
        {
            IsMoneyDirty = false;
        }

        public IEnumerable<IGuildBankItem> GetTabItems(byte tabIndex)
        {
            return items.Values.Where(i => i.TabIndex == tabIndex);
        }

        public IGuildBankItem GetItem(ulong itemGuid)
        {
            return items.TryGetValue(itemGuid, out IGuildBankItem item) ? item : null;
        }

        public uint? GetFirstFreeBagIndex(byte tabIndex)
        {
            var used = new HashSet<uint>(GetTabItems(tabIndex).Select(i => i.BagIndex));
            for (uint index = 0u; index < SlotsPerTab; index++)
                if (!used.Contains(index))
                    return index;

            return null;
        }

        public IGuildBankItem AddItem(byte tabIndex, uint bagIndex, uint itemId, uint stackCount, uint charges, float durability)
        {
            if (!IsValidTab(tabIndex))
                return null;

            var item = new GuildBankItem(ItemManager.Instance.NextItemId, guildId, tabIndex, bagIndex, itemId, stackCount, charges, durability);
            items.Add(item.Guid, item);
            return item;
        }

        public void RemoveItem(IGuildBankItem item)
        {
            if (!items.Remove(item.Guid))
                return;

            item.EnqueueDelete();
            removedItems.Add(item);
        }

        public void Save(CharacterContext context)
        {
            foreach (byte tabIndex in dirtyTabs)
            {
                if (tabsWithRow.Contains(tabIndex))
                {
                    var model = new GuildBankTabModel
                    {
                        Id       = guildId,
                        TabIndex = tabIndex
                    };

                    EntityEntry<GuildBankTabModel> entity = context.Attach(model);
                    model.Name = tabNames[tabIndex];
                    entity.Property(p => p.Name).IsModified = true;
                }
                else
                {
                    context.Add(new GuildBankTabModel
                    {
                        Id       = guildId,
                        TabIndex = tabIndex,
                        Name     = tabNames[tabIndex]
                    });
                    tabsWithRow.Add(tabIndex);
                }
            }
            dirtyTabs.Clear();

            foreach (IGuildBankItem item in items.Values.ToList())
                item.Save(context);

            foreach (IGuildBankItem item in removedItems)
                item.Save(context);
            removedItems.Clear();
        }

        private bool IsValidTab(byte tabIndex)
        {
            return tabIndex < TabCount;
        }
    }
}
