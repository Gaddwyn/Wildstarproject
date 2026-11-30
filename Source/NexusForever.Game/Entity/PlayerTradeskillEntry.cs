using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Crafting;

namespace NexusForever.Game.Entity
{
    public class PlayerTradeskillEntry : IPlayerTradeskillEntry
    {
        /// <summary>
        /// Determines which fields need saving for <see cref="IPlayerTradeskillEntry"/> when being saved to the database.
        /// </summary>
        [Flags]
        public enum TradeskillSaveMask
        {
            None      = 0x0000,
            Create    = 0x0001,
            Delete    = 0x0002,
            Tier      = 0x0004,
            Xp        = 0x0008,
            IsActive  = 0x0010
        }

        public TradeskillType TradeskillId { get; set; }
        public ulong CharacterId { get; set; }

        public uint Tier
        {
            get => tier;
            set
            {
                if (value != tier)
                {
                    tier = value;
                    saveMask |= TradeskillSaveMask.Tier;
                }
            }
        }
        private uint tier;

        public uint Xp
        {
            get => xp;
            set
            {
                if (value != xp)
                {
                    xp = value;
                    saveMask |= TradeskillSaveMask.Xp;
                }
            }
        }
        private uint xp;

        public bool IsActive
        {
            get => isActive;
            set
            {
                if (value != isActive)
                {
                    isActive = value;
                    saveMask |= TradeskillSaveMask.IsActive;
                }
            }
        }
        private bool isActive;

        private TradeskillSaveMask saveMask;

        /// <summary>
        /// Create a new <see cref="IPlayerTradeskillEntry"/> from <see cref="CharacterTradeskillModel"/>.
        /// </summary>
        public PlayerTradeskillEntry(CharacterTradeskillModel model)
        {
            CharacterId  = model.Id;
            TradeskillId = (TradeskillType)model.TradeskillId;
            tier         = model.Tier;
            xp           = model.Xp;
            isActive     = Convert.ToBoolean(model.IsActive);

            saveMask     = TradeskillSaveMask.None;
        }

        /// <summary>
        /// Create a new <see cref="IPlayerTradeskillEntry"/>.
        /// </summary>
        public PlayerTradeskillEntry(ulong owner, TradeskillType tradeskillId, uint tier, bool isActive)
        {
            CharacterId  = owner;
            TradeskillId = tradeskillId;
            this.tier    = tier;
            this.isActive = isActive;

            saveMask     = TradeskillSaveMask.Create;
        }

        /// <summary>
        /// Mark this <see cref="IPlayerTradeskillEntry"/> to be removed from the database.
        /// </summary>
        public void Delete()
        {
            saveMask = TradeskillSaveMask.Delete;
        }

        /// <summary>
        /// Save the <see cref="CharacterTradeskillModel"/> with it's current state.
        /// </summary>
        public void Save(CharacterContext context)
        {
            if (saveMask == TradeskillSaveMask.None)
                return;

            if ((saveMask & TradeskillSaveMask.Delete) != 0)
            {
                context.Remove(new CharacterTradeskillModel
                {
                    Id           = CharacterId,
                    TradeskillId = (uint)TradeskillId
                });
            }
            else if ((saveMask & TradeskillSaveMask.Create) != 0)
            {
                context.Add(new CharacterTradeskillModel
                {
                    Id           = CharacterId,
                    TradeskillId = (uint)TradeskillId,
                    Tier         = Tier,
                    Xp           = Xp,
                    IsActive     = Convert.ToByte(IsActive)
                });
            }
            else
            {
                var model = new CharacterTradeskillModel
                {
                    Id           = CharacterId,
                    TradeskillId = (uint)TradeskillId
                };

                EntityEntry<CharacterTradeskillModel> entity = context.Attach(model);
                if ((saveMask & TradeskillSaveMask.Tier) != 0)
                {
                    model.Tier = Tier;
                    entity.Property(p => p.Tier).IsModified = true;
                }

                if ((saveMask & TradeskillSaveMask.Xp) != 0)
                {
                    model.Xp = Xp;
                    entity.Property(p => p.Xp).IsModified = true;
                }

                if ((saveMask & TradeskillSaveMask.IsActive) != 0)
                {
                    model.IsActive = Convert.ToByte(IsActive);
                    entity.Property(p => p.IsActive).IsModified = true;
                }
            }

            saveMask = TradeskillSaveMask.None;
        }
    }
}
