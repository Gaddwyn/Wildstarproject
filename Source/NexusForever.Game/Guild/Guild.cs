using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Achievement;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Game.Achievement;
using NexusForever.Game.Static.Guild;
using NexusForever.Network.Internal;
using NexusForever.Network.World.Message.Model.Guild;

namespace NexusForever.Game.Guild
{
    public partial class Guild : GuildBase, IGuild
    {
        /// <summary>
        /// Determines which fields need saving for <see cref="IGuild"/> when being saved to the database.
        /// </summary>
        [Flags]
        public enum GuildSaveMask
        {
            None            = 0x0000,
            MessageOfTheDay = 0x0001,
            AdditionalInfo  = 0x0002
        }

        public override GuildType Type => GuildType.Guild;
        public override uint MaxMembers => 40u;

        public IGuildStandard Standard { get; set; }
        public IGuildAchievementManager AchievementManager { get; private set; }
        public IGuildBank Bank { get; private set; }

        public string MessageOfTheDay
        {
            get => messageOfTheDay;
            set
            {
                messageOfTheDay = value;
                saveMask |= GuildSaveMask.MessageOfTheDay;
            }
        }
        private string messageOfTheDay;

        public string AdditionalInfo
        {
            get => additionalInfo;
            set
            {
                additionalInfo = value;
                saveMask |= GuildSaveMask.AdditionalInfo;
            }
        }
        private string additionalInfo;

        private GuildSaveMask saveMask;

        #region Dependency Injection

        public Guild(
            IRealmContext realmContext,
            IInternalMessagePublisher messagePublisher)
            : base(realmContext, messagePublisher)
        {
        }

        #endregion

        /// <summary>
        /// Create a new <see cref="IGuild"/> from an existing database model.
        /// </summary>
        public override void Initialise(GuildModel model)
        {
            Standard           = new GuildStandard(model.GuildData);
            AchievementManager = new GuildAchievementManager(this, model);
            messageOfTheDay    = model.GuildData.MessageOfTheDay;
            additionalInfo     = model.GuildData.AdditionalInfo;

            Bank = new GuildBank(model.Id);
            Bank.Initialise(model);

            base.Initialise(model);
        }

        /// <summary>
        /// Create a new <see cref="IGuild"/> using the supplied parameters.
        /// </summary>
        public void Initialise(string name, string leaderRankName, string councilRankName, string memberRankName, IGuildStandard standard)
        {
            Standard           = standard;
            AchievementManager = new GuildAchievementManager(this);
            messageOfTheDay    = "";
            additionalInfo     = "";

            Initialise(name, leaderRankName, councilRankName, memberRankName);

            Bank = new GuildBank(Id);
        }

        protected override void Save(CharacterContext context, GuildBaseSaveMask baseSaveMask)
        {
            if ((baseSaveMask & GuildBaseSaveMask.Create) != 0)
            {
                context.Add(new GuildDataModel
                {
                    Id                   = Id,
                    AdditionalInfo       = AdditionalInfo,
                    MessageOfTheDay      = MessageOfTheDay,
                    BackgroundIconPartId = (ushort)Standard.BackgroundIcon.GuildStandardPartEntry.Id,
                    ForegroundIconPartId = (ushort)Standard.ForegroundIcon.GuildStandardPartEntry.Id,
                    ScanLinesPartId      = (ushort)Standard.ScanLines.GuildStandardPartEntry.Id,
                    BankMoney            = Bank.Money
                });
            }
            else if (saveMask != GuildSaveMask.None || Bank.IsMoneyDirty)
            {
                // all fields backed by guild_guild_data must be attached/modified together here,
                // GuildBank.Save() only handles bank tabs/items to avoid attaching this row twice in one cycle
                var model = new GuildDataModel
                {
                    Id = Id
                };

                EntityEntry<GuildDataModel> entity = context.Attach(model);
                if ((saveMask & GuildSaveMask.MessageOfTheDay) != 0)
                {
                    model.MessageOfTheDay = MessageOfTheDay;
                    entity.Property(p => p.MessageOfTheDay).IsModified = true;
                }

                if ((saveMask & GuildSaveMask.AdditionalInfo) != 0)
                {
                    model.AdditionalInfo = AdditionalInfo;
                    entity.Property(p => p.AdditionalInfo).IsModified = true;
                }

                if (Bank.IsMoneyDirty)
                {
                    model.BankMoney = Bank.Money;
                    entity.Property(p => p.BankMoney).IsModified = true;
                    Bank.ClearMoneyDirty();
                }

                saveMask = GuildSaveMask.None;
            }

            Bank.Save(context);
            AchievementManager.Save(context);
        }

        public override GuildData Build()
        {
            return new GuildData
            {
                GuildId           = Id,
                GuildName         = Name,
                Flags             = Flags,
                Type              = Type,
                Ranks             = GetGuildRanksPackets().ToList(),
                GuildStandard     = Standard.Build(),
                MemberCount       = (uint)members.Count,
                OnlineMemberCount = (uint)onlineMembers.Count,
                Money             = Bank.Money,
                BankTabCount      = Bank.TabCount,
                BankTabNames      = BuildBankTabNames().ToList(),
                GuildInfo =
                {
                    MessageOfTheDay         = MessageOfTheDay,
                    GuildInfo               = AdditionalInfo,
                    GuildCreationDateInDays = (float)DateTime.Now.Subtract(CreateTime).TotalDays * -1f
                }
            };
        }

        /// <summary>
        /// Set if taxes are enabled for <see cref="IGuild"/>.
        /// </summary>
        public void SetTaxes(bool enabled)
        {
            if (enabled)
                SetFlag(GuildFlag.Taxes);
            else
                RemoveFlag(GuildFlag.Taxes);

            SendGuildFlagUpdate();
        }
    }
}
