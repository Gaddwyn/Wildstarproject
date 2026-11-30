using System.Numerics;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database;
using NexusForever.Database.Auth;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Account;
using NexusForever.Game.Abstract.Achievement;
using NexusForever.Game.Abstract.Challenges;
using NexusForever.Game.Abstract.Reward;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Entity.Movement;
using NexusForever.Game.Abstract.Entity.Stat;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Game.Abstract.Housing;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Map.Instance;
using NexusForever.Game.Abstract.Map.Lock;
using NexusForever.Game.Abstract.Matching.Match;
using NexusForever.Game.Abstract.Matching.Queue;
using NexusForever.Game.Abstract.Pvp;
using NexusForever.Game.Abstract.Reputation;
using NexusForever.Game.Abstract.Trade;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Achievement;
using NexusForever.Game.Character;
using NexusForever.Game.Chat;
using NexusForever.Game.Configuration.Model;
using NexusForever.Game.Guild;
using NexusForever.Game.Housing;
using NexusForever.Game.Map;
using NexusForever.Game.Prerequisite;
using NexusForever.Game.Reputation;
using NexusForever.Game.Static;
using NexusForever.Game.Static.Chat;
using NexusForever.Game.Static.Crafting;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Guild;
using NexusForever.Game.Static.Marketplace;
using NexusForever.Game.Static.Option;
using NexusForever.Game.Static.Pvp;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.RBAC;
using NexusForever.Game.Static.Reputation;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.Game.Static.PVP;
using NexusForever.Game.Static.Setting;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.Internal;
using NexusForever.Network.Internal.Message.Player;
using NexusForever.Network.Session;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Entity.Model;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Model.Abilities;
using NexusForever.Network.World.Message.Model.Marketplace;
using NexusForever.Network.World.Message.Model.Chat;
using NexusForever.Network.World.Message.Model.Info;
using NexusForever.Network.World.Message.Model.Pregame;
using NexusForever.Network.World.Message.Model.Housing;
using NexusForever.Network.World.Message.Model.Pvp;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Network.World.Message.Static;
using NexusForever.Script;
using NexusForever.Script.Template;
using NexusForever.Shared;
using NexusForever.Shared.Configuration;
using NexusForever.Shared.Game;
using NexusForever.Shared.Game.Events;
using NLog;
using Path = NexusForever.Game.Static.PlayerPath.Path;

namespace NexusForever.Game.Entity
{
    public class Player : UnitEntity, IPlayer
    {
        /// <summary>
        /// Determines which fields need saving for <see cref="IPlayer"/> when being saved to the database.
        /// </summary>
        [Flags]
        public enum PlayerSaveMask
        {
            None        = 0x0000,
            Location    = 0x0001,
            Path        = 0x0002,
            Costume     = 0x0004,
            InputKeySet = 0x0008,
            Flags       = 0x0020,
            Innate      = 0x0080,
            Sex         = 0x0100,
            Race        = 0x0200
        }

        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        // TODO: move this to the config file
        private const double SaveDuration = 60d;

        public override EntityType Type => EntityType.Player;

        public IAccount Account { get; private set; }

        public Abstract.Identity Identity { get; private set; }

        public ulong CharacterId { get => Identity.Id; }

        public string Name { get; private set; }

        public Sex Sex
        {
            get => sex;
            set
            {
                sex = value;
                saveMask |= PlayerSaveMask.Sex;

                SetVisualEmit(true);
            }
        }

        private Sex sex;

        public Race Race
        {
            get => race;
            set
            {
                race = value;
                saveMask |= PlayerSaveMask.Race;

                SetVisualEmit(true);
            }
        }

        private Race race;

        public Class Class { get; private set; }

        public CharacterFlag Flags
        {
            get => flags;
            set
            {
                flags = value;
                saveMask |= PlayerSaveMask.Flags;
            }
        }
        private CharacterFlag flags;

        public Path Path
        {
            get => path;
            set
            {
                path = value;
                PathActivatedTime = DateTime.UtcNow;
                saveMask |= PlayerSaveMask.Path;
            }
        }
        private Path path;

        public DateTime PathActivatedTime { get; private set; }

        public InputSets InputKeySet
        {
            get => inputKeySet;
            set
            {
                inputKeySet = value;
                saveMask |= PlayerSaveMask.InputKeySet;
            }
        }
        private InputSets inputKeySet;

        public override uint Level
        {
            get => base.Level;
            set
            {
                base.Level = value;

                CalculateDefaultProperties();
                SetBaseCharacterProperties();
            }
        }

        public DateTime CreateTime { get; private set; }
        public double TimePlayedTotal { get; private set; }
        public double TimePlayedLevel { get; private set; }
        public double TimePlayedSession { get; private set; }

        /// <summary>
        /// Guid of the <see cref="IWorldEntity"/> that currently being controlled by the <see cref="IPlayer"/>.
        /// </summary>
        public uint? ControlGuid { get; private set; }

        /// <summary>
        /// Guid of the <see cref="IPetEntity"/> currently summoned by the <see cref="IPlayer"/>.
        /// </summary>
        public uint? VanityPetGuid { get; set; }

        /// <summary>
        /// Id of the primary group that <see cref="IPlayer"/> is associated with.
        /// </summary>
        public ulong GroupAssociation { get; set; }

        public bool IsSitting => currentChairGuid != null;
        private uint? currentChairGuid;

        // shortcut set of the floating action bar that a spell showed (the Weapon Lockbox), 0 if there is none
        private ushort floatingActionBarSetId;

        // ShortcutType of the shortcut sets whose object is a Spell4, the ShortcutType enum only knows the client side ones (the Weapon Lockbox set 474 holds the "WL- PathSoldier" spells)
        private const uint Spell4ShortcutType = 6u;

        /// <summary>
        /// Returns if <see cref="IPlayer"/> has premium signature subscription.
        /// </summary>
        public bool SignatureEnabled => Account.RbacManager.HasPermission(Permission.Signature);

        public PvPFlag PvPFlags
        {
            get => pvpFlags;
            set
            {
                pvpFlags = value;

                EnqueueToVisible(new ServerUnitPvpStateChange
                {
                    UnitId = Guid,
                    State  = pvpFlags
                });
            }
        }

        private PvPFlag pvpFlags;

        public IGameSession Session { get; private set; }

        public bool IsOnline { get; private set; }

        /// <summary>
        /// Returns if <see cref="IPlayer"/>'s client is currently in a loading screen.
        /// </summary>
        public bool IsLoading { get; set; } = true;

        public IInventory Inventory { get; private set; }
        public ICurrencyManager CurrencyManager { get; }

        public IDuel Duel { get; private set; }
        public bool IgnoreDuelRequests { get; set; }

        public ITrade Trade { get; private set; }
        public IPathManager PathManager { get; private set; }
        public IChallengeManager ChallengeManager { get; private set; }
        public IRewardTrackManager RewardTrackManager { get; private set; }
        public ITaxiManager TaxiManager { get; private set; }
        public IDiscoveryManager DiscoveryManager { get; private set; }
        public IHazardManager HazardManager { get; private set; }
        public uint? CurrentTaxiNode { get; set; }
        public ITradeskillManager TradeskillManager { get; private set; }
        public ITitleManager TitleManager { get; private set; }
        public ISpellManager SpellManager { get; private set; }
        public ICostumeManager CostumeManager { get; private set; }
        public IPetCustomisationManager PetCustomisationManager { get; private set; }
        public ICharacterKeybindingManager KeybindingManager { get; private set; }
        public IDatacubeManager DatacubeManager { get; private set; }
        public IMailManager MailManager { get; private set; }
        public IZoneMapManager ZoneMapManager { get; private set; }
        public IQuestManager QuestManager { get; private set; }
        public ICharacterAchievementManager AchievementManager { get; private set; }
        public ISupplySatchelManager SupplySatchelManager { get; private set; }
        public IXpManager XpManager { get; private set; }
        public IReputationManager ReputationManager { get; private set; }
        public IGuildManager GuildManager { get; }
        public IResidenceManager ResidenceManager { get; }
        public ICinematicManager CinematicManager { get; private set; }
        public ICharacterEntitlementManager EntitlementManager { get; private set; }
        public ILogoutManager LogoutManager { get; private set; }
        public IAppearanceManager AppearanceManager { get; private set; }
        public IResurrectionManager ResurrectionManager { get; private set; }

        public IVendorInfo SelectedVendorInfo { get; set; } // TODO unset this when too far away from vendor

        /// <summary>
        /// Accumulated additive vector position for the crafting discovery mini-game currently in progress at
        /// a station - reset whenever a craft finalises or a discovery succeeds. Not persisted, purely a
        /// runtime UI-session concern like <see cref="SelectedVendorInfo"/>.
        /// </summary>
        public Vector2 CraftingVector { get; set; }
        public uint CraftingAdditiveCount { get; set; }
        public TradeskillType? CraftingTradeskill { get; set; }

        private bool forceSave;
        private UpdateTimer saveTimer = new(SaveDuration);
        private PlayerSaveMask saveMask;

        // the transmat terminal that the player is bound to, Recall - Transmat returns there
        private ushort bindPointId;
        private ushort bindWorldId;
        private Vector3 bindPosition;
        private bool bindExists;
        private bool bindDirty;

        // where the player left the open world: leaving an instance that was entered through a portal or a teleport returns there
        private IMapPosition lastOpenWorldPosition;

        // a mount that was summoned but is not on the map yet: PlatformGuid is only set once the player is seated and until then every summon cast would add another mount
        private IMountEntity pendingMount;
        private DateTime pendingMountTime;

        private readonly UpdateTimer taxiDiscoveryTimer = new(TimeSpan.FromSeconds(2d));

        private Dictionary<Property, Dictionary<ItemSlot, /*value*/float>> itemProperties = new();

        private UpdateTimer relocationTimer = new(TimeSpan.FromSeconds(1));

        #region Dependency Injection

        private readonly IInternalMessagePublisher messagePublisher;
        private readonly IEntityFactory entityFactory;
        private readonly IMatchingManager matchingManager;
        private readonly IMatchManager matchManager;
        private readonly ICreatureInfoManager creatureInfoManager;

        private readonly IStatUpdateManager<IPlayer> statUpdateManager;

        public Player(
            IMovementManager movementManager,
            IEntitySummonFactory entitySummonFactory,
            IStatUpdateManager<IPlayer> statUpdateManager,
            ISpellFactory spellFactory,
            IInternalMessagePublisher messagePublisher,
            IEntityFactory entityFactory,
            ICreatureInfoManager creatureInfoManager,
            IMatchingManager matchingManager,
            IMatchManager matchManager,
            ICurrencyManager currencyManager,
            IGuildManager guildManager,
            IResidenceManager residenceManager,
            IResurrectionManager resurrectionManager,
            IQuestManager questManager)
            : base(movementManager, entitySummonFactory, statUpdateManager, spellFactory)
        {
            this.messagePublisher    = messagePublisher;

            // TODO: can this be replaced by IEntitySummonFactory?
            this.entityFactory       = entityFactory;
            this.creatureInfoManager = creatureInfoManager;
            this.matchingManager     = matchingManager;
            this.matchManager        = matchManager;

            this.statUpdateManager   = statUpdateManager;

            // managers
            CurrencyManager     = currencyManager;
            GuildManager        = guildManager;
            ResidenceManager    = residenceManager;
            ResurrectionManager = resurrectionManager;
            QuestManager        = questManager;
        }

        #endregion

        /// <summary>
        /// Initialise <see cref="IPlayer"/> from supplied <see cref="IGameSession"/> and <see cref="CharacterModel"/>.
        /// </summary>
        public void Initialise(IGameSession session, IAccount account, CharacterModel model)
        {
            ActivationRange   = BaseMap.DefaultVisionRange;

            Session           = session;

            Account           = account;
            Identity          = new Abstract.Identity { Id = model.Id, RealmId = RealmContext.Instance.RealmId };
            Name              = model.Name;
            sex               = (Sex)model.Sex;
            race              = (Race)model.Race;
            Class             = (Class)model.Class;
            path              = (Path)model.ActivePath;
            PathActivatedTime = model.PathActivatedTimestamp;
            InputKeySet       = (InputSets)model.InputKeySet;
            Faction1          = (Faction)model.FactionId;
            Faction2          = (Faction)model.FactionId;
            flags             = (CharacterFlag)model.Flags;

            if (model.Bind != null)
            {
                bindPointId  = model.Bind.BindPointId;
                bindWorldId  = model.Bind.WorldId;
                bindPosition = new Vector3(model.Bind.X, model.Bind.Y, model.Bind.Z);
                bindExists   = true;
            }

            CreateTime        = model.CreateTime;
            TimePlayedTotal   = model.TimePlayedTotal;
            TimePlayedLevel   = model.TimePlayedLevel;

            statUpdateManager.Initialise(this);

            foreach (CharacterStatModel statModel in model.Stat)
                stats.Add((Static.Entity.Stat)statModel.Stat, new StatValue(statModel));

            SetStat(Static.Entity.Stat.Sheathed, 1u);

            // temp
            SetStat(Static.Entity.Stat.Dash, 200F);
            // sprint
            SetStat(Static.Entity.Stat.Resource0, 500f);

            CalculateDefaultProperties();
            SetBaseCharacterProperties();

            MaxInterruptArmour = 0;

            scriptCollection = ScriptManager.Instance.InitialiseOwnedCollection<IPlayer>(this);
            ScriptManager.Instance.InitialiseEntityScripts<IPlayer>(scriptCollection, this, null);

            // managers
            EntitlementManager      = new CharacterEntitlementManager(this, model);
            Account.RewardPropertyManager.Initialise(this);

            CostumeManager          = new CostumeManager(this, model);
            Inventory               = new Inventory(this, model);
            CurrencyManager.Initialise(this, model);
            PathManager             = new PathManager(this, model);
            ChallengeManager        = new Challenges.ChallengeManager(this, model);
            RewardTrackManager      = new Reward.RewardTrackManager(this, model);
            TaxiManager             = new TaxiManager(this, model);
            DiscoveryManager        = new DiscoveryManager(this, model);
            HazardManager           = new HazardManager(this);
            TradeskillManager       = new TradeskillManager(this, model);
            TitleManager            = new TitleManager(this, model);
            SpellManager            = new SpellManager(this, model);
            PetCustomisationManager = new PetCustomisationManager(this, model);
            KeybindingManager       = new CharacterKeybindingManager(this, model);
            DatacubeManager         = new DatacubeManager(this, model);
            MailManager             = new MailManager(this, model);
            ZoneMapManager          = new ZoneMapManager(this, model);
            QuestManager.Initialise(this, model);
            AchievementManager      = new CharacterAchievementManager(this, model);
            SupplySatchelManager    = new SupplySatchelManager(this, model);
            XpManager               = new XpManager(this, model);
            ReputationManager       = new ReputationManager(this, model);
            GuildManager.Initialise(this, model);
            ResidenceManager.Initialise(this);
            CinematicManager        = new CinematicManager(this);

            LogoutManager           = new LogoutManager(this);
            LogoutManager.OnTimerFinished += Logout;

            AppearanceManager       = new AppearanceManager(this, model);
            ResurrectionManager.Initalise(this);

            // do dependant stat balance after all stats and properties have been set
            SetDependantStatBalance(true);
            foreach (IPropertyValue property in GetProperties())
                DependantStatBalance(property);

            PlayerManager.Instance.AddPlayer(this);
        }

        private void SetBaseCharacterProperties()
        {
            var baseProperties  = CharacterManager.Instance.GetCharacterBaseProperties();
            var classProperties = CharacterManager.Instance.GetCharacterClassBaseProperties(Class);

            foreach (IPropertyModifier propertyValue in baseProperties.Concat(classProperties))
                SetBaseProperty(propertyValue.Property, propertyValue.GetValue(Level));
        }

        public override void Update(double lastTick)
        {
            LogoutManager.Update(lastTick);

            // don't process world updates while logout is finalising
            if (LogoutManager.State is LogoutState.Logout or LogoutState.Finished)
                return;

            base.Update(lastTick);

            TitleManager.Update(lastTick);
            SpellManager.Update(lastTick);
            CostumeManager.Update(lastTick);
            QuestManager.Update(lastTick);

            taxiDiscoveryTimer.Update(lastTick);
            if (taxiDiscoveryTimer.HasElapsed)
            {
                DiscoverNearbyTaxiNodes();
                taxiDiscoveryTimer.Reset();
            }
            PathManager.Update(lastTick);
            ChallengeManager.Update(lastTick);
            DiscoveryManager.Update(lastTick);
            HazardManager.Update(lastTick);

            // only the challenger drives the shared duel timer, otherwise it would tick twice per frame
            if (Duel?.Challenger == this)
                Duel.Update(lastTick);
            ResurrectionManager.Update(lastTick);

            relocationTimer.Update(lastTick);
            if (relocationTimer.HasElapsed)
            {
                messagePublisher.PublishAsync(new PlayerPositionUpdatedMessage
                {
                    Identity = Identity.ToInternalIdentity(),
                    Position = new Network.Internal.Message.Shared.Position
                    {
                        X = Position.X,
                        Y = Position.Y,
                        Z = Position.Z
                    }
                }).FireAndForgetAsync();

                relocationTimer.Reset(false);
            }

            saveTimer.Update(lastTick);
            if (saveTimer.HasElapsed || forceSave)
            {
                forceSave = false;

                double timeSinceLastSave = GetTimeSinceLastSave();
                TimePlayedSession += timeSinceLastSave;
                TimePlayedLevel += timeSinceLastSave;
                TimePlayedTotal += timeSinceLastSave;

                Save();
            }
        }

        public override void Dispose()
        {
            base.Dispose();
            QuestManager.Dispose();
        }

        /// <summary>
        /// Save <see cref="IPlayer"/> to database, invoke supplied <see cref="Action"/> once save is complete.
        /// </summary>
        /// <remarks>
        /// This is a delayed save, <see cref="AuthContext"/> changes are saved first followed by <see cref="CharacterContext"/> changes.
        /// Packets for session will not be handled until save is complete.
        /// </remarks>
        public void Save(Action callback = null)
        {
            Session.Events.EnqueueEvent(new TaskEvent(DatabaseManager.Instance.GetDatabase<AuthDatabase>().Save(Save),
            () =>
            {
                Session.Events.EnqueueEvent(new TaskEvent(DatabaseManager.Instance.GetDatabase<CharacterDatabase>().Save(Save),
                () =>
                {
                    callback?.Invoke();
                    Session.CanProcessIncomingPackets = true;
                    saveTimer.Resume();
                }));
            }));

            saveTimer.Reset(false);

            // prevent packets from being processed until asynchronous player save task is complete
            Session.CanProcessIncomingPackets = false;
        }

        /// <summary>
        /// Save <see cref="IPlayer"/> to database.
        /// </summary>
        /// <remarks>
        /// This is an instant save, <see cref="AuthContext"/> changes are saved first followed by <see cref="CharacterContext"/> changes.
        /// This will block the calling thread until the database save is complete.
        /// </remarks>
        public async void SaveDirect()
        {
            await DatabaseManager.Instance.GetDatabase<AuthDatabase>().Save(Save);
            await DatabaseManager.Instance.GetDatabase<CharacterDatabase>().Save(Save);
        }

        /// <summary>
        /// Save database changes for <see cref="Player"/> to <see cref="AuthContext"/>.
        /// </summary>
        public void Save(AuthContext context)
        {
            Account.Save(context);
        }

        /// <summary>
        /// Save database changes for <see cref="Player"/> to <see cref="CharacterContext"/>.
        /// </summary>
        public void Save(CharacterContext context)
        {
            SaveBindPoint(context);

            var model = new CharacterModel
            {
                Id = CharacterId
            };

            EntityEntry<CharacterModel> entity = context.Attach(model);

            if (saveMask != PlayerSaveMask.None)
            {
                if ((saveMask & PlayerSaveMask.Location) != 0)
                {
                    model.LocationX = Position.X;
                    entity.Property(p => p.LocationX).IsModified = true;

                    model.LocationY = Position.Y;
                    entity.Property(p => p.LocationY).IsModified = true;

                    model.LocationZ = Position.Z;
                    entity.Property(p => p.LocationZ).IsModified = true;

                    model.RotationX = Rotation.X;
                    entity.Property(p => p.RotationX).IsModified = true;

                    model.RotationY = Rotation.Y;
                    entity.Property(p => p.RotationY).IsModified = true;

                    model.RotationZ = Rotation.Z;
                    entity.Property(p => p.RotationZ).IsModified = true;

                    model.WorldId = (ushort)Map.Entry.Id;
                    entity.Property(p => p.WorldId).IsModified = true;

                    model.WorldZoneId = (ushort)(Zone?.Id ?? 0);
                    entity.Property(p => p.WorldZoneId).IsModified = true;
                }

                if ((saveMask & PlayerSaveMask.Path) != 0)
                {
                    model.ActivePath = (uint)Path;
                    entity.Property(p => p.ActivePath).IsModified = true;
                    model.PathActivatedTimestamp = PathActivatedTime;
                    entity.Property(p => p.PathActivatedTimestamp).IsModified = true;
                }

                if ((saveMask & PlayerSaveMask.InputKeySet) != 0)
                {
                    model.InputKeySet = (sbyte)InputKeySet;
                    entity.Property(p => p.InputKeySet).IsModified = true;
                }

                if ((saveMask & PlayerSaveMask.Flags) != 0)
                {
                    model.Flags = (uint)Flags;
                    entity.Property(p => p.Flags).IsModified = true;
                }

                if ((saveMask & PlayerSaveMask.Sex) != 0)
                {
                    model.Sex = (byte)Sex;
                    entity.Property(p => p.Sex).IsModified = true;                    
                }

                if ((saveMask & PlayerSaveMask.Race) != 0)
                {
                    model.Race = (byte)Race;
                    entity.Property(p => p.Race).IsModified = true;
                }

                saveMask = PlayerSaveMask.None;
            }

            model.TimePlayedLevel = (uint)TimePlayedLevel;
            entity.Property(p => p.TimePlayedLevel).IsModified = true;
            model.TimePlayedTotal = (uint)TimePlayedTotal;
            entity.Property(p => p.TimePlayedTotal).IsModified = true;

            model.IsOnline = IsOnline;
            entity.Property(p => p.IsOnline).IsModified = true;

            if (!IsOnline)
            {
                model.LastOnline = DateTime.UtcNow;
                entity.Property(p => p.LastOnline).IsModified = true;
            }

            foreach (IStatValue stat in stats.Values)
                stat.SaveCharacter(CharacterId, context);

            Inventory.Save(context);
            CurrencyManager.Save(context);
            PathManager.Save(context);
            TaxiManager.Save(context);
            DiscoveryManager.Save(context);
            RewardTrackManager.Save(context);
            ChallengeManager.Save(context);
            TradeskillManager.Save(context);
            TitleManager.Save(context);
            CostumeManager.Save(context);
            PetCustomisationManager.Save(context);
            KeybindingManager.Save(context);
            SpellManager.Save(context);
            DatacubeManager.Save(context);
            MailManager.Save(context);
            ZoneMapManager.Save(context);
            QuestManager.Save(context);
            AchievementManager.Save(context);
            SupplySatchelManager.Save(context);
            XpManager.Save(context);
            ReputationManager.Save(context);
            GuildManager.Save(context);
            EntitlementManager.Save(context);
            AppearanceManager.Save(context);
        }

        protected override IEntityModel BuildEntityModel()
        {
            return new PlayerEntityModel
            {
                Id        = CharacterId,
                RealmId   = RealmContext.Instance.RealmId,
                Name      = Name,
                Race      = Race,
                Class     = Class,
                Sex       = Sex,
                Bones     = AppearanceManager.GetBones()
                    .Select(b => b.BoneValue)
                    .ToList(),
                Title     = TitleManager.ActiveTitleId,
                GuildIds  = GuildManager
                    .Select(g => g.Id)
                    .ToList(),
                GuildName = GuildManager.GuildAffiliation?.Name,
                GuildType = GuildManager.GuildAffiliation?.Type ?? GuildType.None,
                PvPFlag   = PvPFlags,

                // We use Group 1 as the "dominant group"
                GroupId   = GroupAssociation
            };
        }

        public override void OnAddToMap(IBaseMap map, uint guid, Vector3 vector)
        {
            // this must come before OnAddToMap
            // the client UI initialises the Holomark checkboxes during OnDocumentReady
            SendCharacterFlagsUpdated();

            base.OnAddToMap(map, guid, vector);

            // resummon vanity pet if it existed before teleport
            if (pendingTeleport?.VanityPetId != null)
            {
                ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(pendingTeleport.VanityPetId.Value);
                if (creatureInfo != null)
                {
                    // TODO: this should really be replaced with EntitySummonFactory
                    var pet = entityFactory.CreateEntity<IPetEntity>();
                    pet.Initialise(this, creatureInfo);
                    pet.AddToMap(map, Position);
                }
            }

            SendPacketsAfterAddToMap();

            if (!IsAlive)
            {
                if (pendingTeleport.Resurrect)
                    Map.Resurrect(ResurrectionType.WakeHere, this);
                else
                    OnDeath(null);
            }

            if (PreviousMap == null)
                OnLogin();

            messagePublisher.PublishAsync(new PlayerWorldUpdatedMessage
            {
                Identity    = Identity.ToInternalIdentity(),
                WorldId     = Map.Entry.Id
            }).FireAndForgetAsync();
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> is relocated.
        /// </summary>
        protected override void OnRelocate(Vector3 vector)
        {
            base.OnRelocate(vector);
            saveMask |= PlayerSaveMask.Location;

            ZoneMapManager.OnRelocate(vector);

            if (!relocationTimer.IsTicking)
                relocationTimer.Resume();
        }

        protected override void OnZoneUpdate()
        {
            if (Zone != null)
            {
                TextTable tt = GameTableManager.Instance.GetTextTable(Language.English);
                if (tt != null)
                {
                    GlobalChatManager.Instance.SendMessage(Session, $"New Zone: ({Zone.Id}){tt.GetEntry(Zone.LocalizedTextIdName)}");
                }

                uint tutorialId = AssetManager.Instance.GetTutorialIdForZone(Zone.Id);
                if (tutorialId > 0)
                {
                    Session.EnqueueMessageEncrypted(new ServerTutorial
                    {
                        TutorialId = tutorialId
                    });
                }

                // entering a zone also counts as entering every zone above it, eg. quest 6844 "The Path to Celestion" asks for
                // Greenbough Glen (1558) while the portal lands in its sub-zone Glenview's Bulwark (1569)
                // TODO: not verified against retail, which may only credit the zone the player actually stands in
                WorldZoneEntry enteredZone = Zone;
                for (int depth = 0; enteredZone != null && depth < 8; depth++)
                {
                    QuestManager.ObjectiveUpdate(QuestObjectiveType.EnterZone, enteredZone.Id, 1);
                    enteredZone = enteredZone.ParentZoneId != 0u
                        ? GameTableManager.Instance.WorldZone.GetEntry(enteredZone.ParentZoneId)
                        : null;
                }
            }

            ZoneMapManager.OnZoneUpdate();
            PathManager.OnZoneUpdate();
            ChallengeManager.OnZoneUpdate();

            messagePublisher.PublishAsync(new PlayerWorldZoneUpdatedMessage
            {
                Identity    = Identity.ToInternalIdentity(),
                WorldZoneId = (ushort)Zone?.Id,
            }).FireAndForgetAsync();
        }

        private void SendPacketsAfterAddToMap()
        {
            DateTime start = DateTime.UtcNow;

            SendInGameTime();
            PathManager.SendInitialPackets();
            RewardTrackManager.SendInitialPackets();
            TradeskillManager.SendInitialPackets();
            TaxiManager.SendInitialPackets();
            BuybackManager.Instance.SendBuybackItems(this);

            ResidenceManager.SendHousingBasics();
            Session.EnqueueMessageEncrypted(new ServerHousingNeighbours());
            Session.EnqueueMessageEncrypted(new ServerInstanceSettings() { ClientEntitySendUpdateInterval = 125 });

            SetControl(this);

            CostumeManager.SendInitialPackets();
            Account.CostumeManager.SendInitialPackets();

            if (PreviousMap == null)
            {
                var playerCreate = new ServerPlayerCreate
                {
                    ItemProficiencies = GetItemProficiencies(),
                    FactionData       = new ServerPlayerCreate.Faction
                    {
                        FactionId          = Faction1, // This does not do anything for the player's "main" faction. Exiles/Dominion
                        FactionReputations = ReputationManager
                            .Select(r => new ServerPlayerCreate.Faction.FactionReputation
                            {
                                FactionId = r.Id,
                                Value     = r.Amount
                            })
                            .ToList()
                    },
                    ActiveCostumeIndex    = CostumeManager.CostumeIndex ?? -1,
                    BindPointId           = bindPointId,
                    InputKeySet           = (uint)InputKeySet,
                    CharacterEntitlements = EntitlementManager
                        .Select(e => new ServerPlayerCreate.CharacterEntitlement
                        {
                            Entitlement = e.Type,
                            Count       = e.Amount
                        })
                        .ToList(),
                    TradeskillMaterials   = SupplySatchelManager.BuildNetworkPacket(),
                    Xp                    = XpManager.TotalXp,
                    RestBonusXp           = XpManager.RestBonusXp
                };

                foreach (ICurrency currency in CurrencyManager)
                    playerCreate.Money[(byte)currency.Id - 1] = currency.Amount;

                foreach (IItem item in Inventory
                    .Where(b => b.Location != InventoryLocation.Ability)
                    .SelectMany(i => i))
                {
                    playerCreate.Inventory.Add(new InventoryItem
                    {
                        Item   = item.Build(),
                        Reason = ItemUpdateReason.NoReason
                    });
                }

                playerCreate.SpecIndex = SpellManager.ActiveActionSet;
                Session.EnqueueMessageEncrypted(playerCreate);
            }

            TitleManager.SendTitles();
            SpellManager.SendInitialPackets();
            PetCustomisationManager.SendInitialPackets();
            DatacubeManager.SendInitialPackets();
            MailManager.SendInitialPackets();
            ZoneMapManager.SendInitialPackets();
            Account.CurrencyManager.SendInitialPackets();
            QuestManager.SendInitialPackets();
            AchievementManager.SendInitialPackets(null);
            Account.RewardPropertyManager.SendInitialPackets();
            ResurrectionManager.SendInitialPackets();

            Session.EnqueueMessageEncrypted(new ServerPhaseVisibilityWorldLocation
            {
                PhasesIPerceive = 1,
                PhasesThatPerceiveMe = 1
            });

            log.Trace($"Player {Name} took {(DateTime.UtcNow - start).TotalMilliseconds}ms to send packets after add to map.");
        }

        public ItemProficiency GetItemProficiencies()
        {
            //TODO: Store proficiencies in DB table and load from there. Do they change ever after creation? Perhaps something for use on custom servers?
            ClassEntry classEntry = GameTableManager.Instance.Class.GetEntry((ulong)Class);
            return (ItemProficiency)classEntry.StartingItemProficiencies;
        }

        protected override void OnRemoveFromMap()
        {
            Duel?.OnParticipantRemoved(this);
            Trade?.OnParticipantRemoved(this);

            DestroyDependents();
            base.OnRemoveFromMap();
        }

        /// <summary>
        /// Returns if <see cref="IGridEntity"/> can see supplied <see cref="IGridEntity"/>.
        /// </summary>
        protected override bool CanSeeEntity(IGridEntity entity)
        {
            // a "Discovery" that this character uncovered is gone for them, not for the others
            if (entity is IWorldEntity discovery && DiscoveryManager.HasUncovered(discovery))
                return false;

            bool? canSeeMe = entity.InvokeScriptCollection<bool, ICanSeeMeScript>(c => c.CanSeeMe(this));
            if (canSeeMe != null && !canSeeMe.Value)
                return false;

            // TODO: implement me...
            /*if (entity is IWorldEntity worldEntity && worldEntity.CreatureInfo != null)
            {
                if (worldEntity.CreatureInfo.PrerequisiteVisibilityEntry != null
                    && !PrerequisiteManager.Instance.Meets(this, worldEntity.CreatureInfo.PrerequisiteVisibilityEntry.Id))
                        return false;
            }*/

            return base.CanSeeEntity(entity);
        }

        /// <summary>
        /// Add tracked <see cref="IGridEntity"/> that is in vision range.
        /// </summary>
        protected override void AddVisible(IGridEntity entity)
        {
            base.AddVisible(entity);

            if (entity is IWorldEntity worldEntity)
            {
                Session.EnqueueMessageEncrypted(worldEntity.BuildCreatePacket(IsLoading));
                PathManager?.OnEntityVisible(worldEntity);
            }

            if (entity is IPlayer playerEntity)
                Session.EnqueueMessageEncrypted(new ServerSetUnitPathType
                {
                    UnitId = playerEntity.Guid,
                    Path = playerEntity.Path
                });

            if (entity == this)
            {
                Session.EnqueueMessageEncrypted(new ServerPlayerChanged
                {
                    Guid = entity.Guid,
                    Unknown1 = 1
                });
            }

            if (entity is IUnitEntity unitEntity && unitEntity.InCombat)
            {
                Session.EnqueueMessageEncrypted(new ServerUnitEnteredCombat
                {
                    UnitId = unitEntity.Guid,
                    InCombat = unitEntity.InCombat
                });
            }
        }

        /// <summary>
        /// Remove tracked <see cref="IGridEntity"/> that is no longer in vision range.
        /// </summary>
        protected override void RemoveVisible(IGridEntity entity)
        {
            base.RemoveVisible(entity);

            if (entity is IWorldEntity && entity != this)
            {
                Session.EnqueueMessageEncrypted(new ServerEntityDestroy
                {
                    Guid     = entity.Guid,
                    Unknown0 = true
                });
            }
        }

        protected override void AddVisible(uint gridX, uint gridZ)
        {
            base.AddVisible(gridX, gridZ);
            Map.GridAddVisiblePlayer(gridX, gridZ);
        }

        protected override void RemoveVisible(uint gridX, uint gridZ)
        {
            base.RemoveVisible(gridX, gridZ);
            Map.GridRemoveVisiblePlayer(gridX, gridZ);
        }

        /// <summary>
        /// Set the <see cref="IWorldEntity"/> that currently being controlled by the <see cref="IPlayer"/>.
        /// </summary>
        public void SetControl(IWorldEntity entity)
        {
            if (ControlGuid != null)
            {
                IWorldEntity control = Map.GetEntity<IWorldEntity>(ControlGuid.Value);
                if (control != null)
                    control.ControllerGuid = null;
            }

            ControlGuid = entity?.Guid;

            if (ControlGuid != null)
            {
                entity.ControllerGuid = Guid;

                Session.EnqueueMessageEncrypted(new ServerMovementControl
                {
                    Ticket    = 1,
                    Immediate = true,
                    UnitId    = ControlGuid.Value
                });
            }
            else
                Session.EnqueueMessageEncrypted(new ServerMovementControlRemove());
        }

        private void Logout()
        {
            OnLogout();
            Cleanup();
        }

        private void Cleanup()
        {
            log.Trace($"Cleanup for character {Name}({CharacterId})...");

            PlayerManager.Instance.RemovePlayer(this);
            CleanupManager.Instance.AddPlayer(this);

            log.Trace($"Waiting to cleanup character {Name}({CharacterId})...");

            Session.Events.EnqueueEvent(new TimeoutPredicateEvent(TimeSpan.FromSeconds(15), CanCleanup,
                () =>
            {
                try
                {
                    log.Trace($"Cleanup for character {Name}({CharacterId}) has started...");

                    Save(() =>
                    {
                        if (Map != null)
                            RemoveFromMap();

                        messagePublisher.PublishAsync(new PlayerLoggedOutMessage
                        {
                            Identity = Identity.ToInternalIdentity()
                        }).FireAndForgetAsync();

                        Dispose();
                    });
                }
                finally
                {
                    CleanupManager.Instance.RemovePlayer(this);
                    log.Trace($"Cleanup for character {Name}({CharacterId}) has completed.");

                    LogoutManager.State = LogoutState.Finished;
                }
            }));
        }

        private bool CanCleanup()
        {
            return pendingTeleport == null;
        }

        private void OnLogin()
        {
            scriptCollection.Invoke<IPlayerScript>(s => s.OnLogin());

            string motd = RealmContext.Instance.Motd;
            if (motd?.Length > 0)
                GlobalChatManager.Instance.SendMessage(Session, motd, "MOTD", ChatChannelType.Realm);

            GuildManager.OnLogin();

            ShutdownManager.Instance.OnLogin(this);

            matchingManager.OnLogin(this);
            matchManager.OnLogin(this);

            IsOnline = true;
            forceSave = true;

            Session.EnqueueMessageEncrypted(new ServerMarketplaceStatus
            {
                Status = MarketplaceStatus.CommoditiesDisabled // commodity exchange isn't implemented yet
            });

            messagePublisher.PublishAsync(new PlayerLoggedInMessage
            {
                Identity  = Identity.ToInternalIdentity(),
                AccountId = Account.Id
            }).FireAndForgetAsync();
        }

        private void OnLogout()
        {
            GuildManager.OnLogout();

            matchingManager.OnLogout(this);
            matchManager.OnLogout(this);

            IsOnline = false;

            scriptCollection.Invoke<IPlayerScript>(s => s.OnLogout());
        }

        /// <summary>
        /// Returns if <see cref="IPlayer"/> can teleport.
        /// </summary>
        public bool CanTeleport() => pendingTeleport == null && !pendingLocalTeleport;

        private PendingTeleport pendingTeleport;
        private bool pendingLocalTeleport;

        /// <summary>
        /// Teleport <see cref="IPlayer"/> to supplied location.
        /// </summary>
        public void TeleportTo(ushort worldId, float x, float y, float z, IMapLock mapLock = null, TeleportReason reason = TeleportReason.Relocate)
        {
            WorldEntry entry = GameTableManager.Instance.World.GetEntry(worldId);
            if (entry == null)
                throw new ArgumentException($"{worldId} is not a valid world id!");

            TeleportTo(entry, new Vector3(x, y, z), mapLock, reason);
        }

        /// <summary>
        /// Teleport <see cref="IPlayer"/> to supplied location.
        /// </summary>
        public void TeleportTo(WorldEntry entry, Vector3 position, IMapLock mapLock = null, TeleportReason reason = TeleportReason.Relocate)
        {
            TeleportTo(new MapPosition
            {
                Info = new MapInfo
                {
                    Entry   = entry,
                    MapLock = mapLock
                },
                Position = position
            }, reason);
        }

        /// <summary>
        /// Teleport <see cref="IPlayer"/> to supplied location.
        /// </summary>
        public void TeleportTo(IMapPosition mapPosition, TeleportReason reason = TeleportReason.Relocate)
        {
            if (!CanTeleport())
            {
                SendGenericError(GenericError.InstanceTransferPending);
                return;
            }

            if (DisableManager.Instance.IsDisabled(DisableType.World, mapPosition.Info.Entry.Id))
            {
                SendSystemMessage($"Unable to teleport to world {mapPosition.Info.Entry.Id} because it is disabled.");
                return;
            }

            // store vanity pet summoned before teleport so it can be summoned again after being added to the new map
            uint? vanityPetId = null;
            if (VanityPetGuid != null)
            {
                IPetEntity pet = GetVisible<IPetEntity>(VanityPetGuid.Value);
                vanityPetId = pet?.CreatureId;
            }

            pendingTeleport = new PendingTeleport
            {
                Reason      = reason,
                MapPosition = mapPosition,
                VanityPetId = vanityPetId,
                Resurrect   = reason == TeleportReason.EndMatch && !IsAlive
            };

            SetControl(null);

            IMapPosition source = null;
            if (Map != null)
            {
                source = new MapPosition
                {
                    Info = new MapInfo
                    {
                        Entry   = Map.Entry,
                        MapLock = (Map as IMapInstance)?.MapLock
                    },
                    Position = Position
                };
            }

            // where leaving an instance returns the player to, see GetOpenWorldReturnPosition
            if (source != null && Map is not IMapInstance)
                lastOpenWorldPosition = source;

            MapManager.Instance.AddToMap(this, source, mapPosition, OnAddToMap, OnTeleportToFailed, OnTeleportToFailed);

            log.Trace($"Teleporting {Name}({CharacterId}) to map: {mapPosition.Info.Entry.Id}, instance: {mapPosition.Info.MapLock?.InstanceId ?? null}.");
        }

        private void SaveBindPoint(CharacterContext context)
        {
            if (!bindDirty)
                return;

            var model = new CharacterBindModel
            {
                Id          = CharacterId,
                BindPointId = bindPointId,
                WorldId     = bindWorldId,
                X           = bindPosition.X,
                Y           = bindPosition.Y,
                Z           = bindPosition.Z
            };

            if (!bindExists)
                context.Add(model);
            else
            {
                EntityEntry<CharacterBindModel> entity = context.Attach(model);
                entity.Property(p => p.BindPointId).IsModified = true;
                entity.Property(p => p.WorldId).IsModified     = true;
                entity.Property(p => p.X).IsModified           = true;
                entity.Property(p => p.Y).IsModified           = true;
                entity.Property(p => p.Z).IsModified           = true;
            }

            bindExists = true;
            bindDirty  = false;
        }

        /// <summary>
        /// Bind <see cref="IPlayer"/> to the supplied bind point (transmat terminal), Recall - Transmat returns here.
        /// </summary>
        public void SetBindPoint(ushort bindPointId, ushort worldId, Vector3 position)
        {
            this.bindPointId = bindPointId;
            bindWorldId      = worldId;
            bindPosition     = position;
            bindDirty        = true;

            // the client only offers Recall - Transmat once it knows a bind point (ServerPlayerCreate sends the same value at login)
            Session.EnqueueMessageEncrypted(new NexusForever.Network.World.Message.Model.Player.ServerBindPoint
            {
                BindPointId = bindPointId
            });
        }

        /// <summary>
        /// Return the world and position of the bind point, false if <see cref="IPlayer"/> has never bound.
        /// </summary>
        public bool TryGetBindPoint(out ushort worldId, out Vector3 position)
        {
            worldId  = bindWorldId;
            position = bindPosition;
            return bindExists || bindDirty;
        }

        /// <summary>
        /// Return where leaving an instance takes <see cref="IPlayer"/>, where they left the open world, else their bind point, else null.
        /// </summary>
        public IMapPosition GetOpenWorldReturnPosition()
        {
            if (lastOpenWorldPosition != null)
                return lastOpenWorldPosition;

            if (!TryGetBindPoint(out ushort worldId, out Vector3 position))
                return null;

            WorldEntry entry = GameTableManager.Instance.World.GetEntry(worldId);
            if (entry == null)
                return null;

            return new MapPosition
            {
                Info     = new MapInfo { Entry = entry },
                Position = position
            };
        }

        /// <summary>
        /// Return true if a kiosk of the supplied taxi node is visible and within range of <see cref="IPlayer"/>.
        /// </summary>
        public bool IsNearTaxiNode(uint taxiNodeId, float range)
        {
            return visibleEntities.Values
                .OfType<IWorldEntity>()
                .Any(e => e.CreatureInfo?.Entry?.TaxiNodeId == taxiNodeId
                    && Vector3.DistanceSquared(e.Position, Position) <= range * range);
        }

        /// <summary>
        /// Discover the taxi kiosks (Creature2.taxiNodeId) that <see cref="IPlayer"/> is standing near.
        /// </summary>
        private void DiscoverNearbyTaxiNodes()
        {
            const float discoveryRange = 30f;

            foreach (IWorldEntity kiosk in visibleEntities.Values.OfType<IWorldEntity>().ToList())
            {
                uint taxiNodeId = kiosk.CreatureInfo?.Entry?.TaxiNodeId ?? 0u;
                if (taxiNodeId == 0u || TaxiManager.IsDiscovered(taxiNodeId))
                    continue;

                if (Vector3.DistanceSquared(kiosk.Position, Position) <= discoveryRange * discoveryRange)
                    TaxiManager.Discover(taxiNodeId);
            }
        }

        /// <summary>
        /// Show loading screen for supplied <see cref="IMapPosition"/>.
        /// </summary>
        public void ShowLoadingScreen(IMapPosition position)
        {
            IsLoading = true;

            Session.EnqueueMessageEncrypted(new ServerChangeWorld
            {
                WorldId  = (ushort)position.Info.Entry.Id,
                Position = new Position(position.Position)
            });
        }

        /// <summary>
        /// Teleport <see cref="IPlayer"/> to supplied location.
        /// </summary>
        public void TeleportToLocal(Vector3 position, bool showLoadingScreen = true, Action<Vector3> callback = null)
        {
            if (!CanTeleport())
            {
                SendGenericError(GenericError.InstanceTransferPending);
                return;
            }

            pendingLocalTeleport = true;

            if (showLoadingScreen)
                Session.EnqueueMessageEncrypted(new ServerLoadingScreen());

            if (callback != null)
            {
                RelocateOnMap(position, (vector) =>
                {
                    OnTeleportToLocal(vector);
                    callback.Invoke(vector);
                });
            }
            else
                RelocateOnMap(position, OnTeleportToLocal);

            log.Trace($"Teleporting {Name}({CharacterId}) to location {position.X}, {position.Y}, {position.Z}.");
        }

        private void OnTeleportToLocal(Vector3 position)
        {
            SetControl(null);

            MovementManager.SetPosition(position, false);
            MovementManager.BroadcastNetworkEntityCommands();

            SetControl(this);

            if (VanityPetGuid != null)
            {
                IPetEntity pet = Map.GetEntity<IPetEntity>(VanityPetGuid.Value);
                pet?.RelocateOnMap(position);
            }

            pendingLocalTeleport = false;
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> teleport fails.
        /// </summary>
        private void OnTeleportToFailed(GenericError error)
        {
            if (Map != null)
            {
                SendGenericError(error);
                pendingTeleport = null;

                SetControl(this);

                log.Trace($"Error {error} occured during teleport for {Name}({CharacterId})!");
            }
            else
            {
                // player failed prerequisites to enter map on login
                // can not proceed, disconnect the client with a message
                Session.EnqueueMessageEncrypted(new ServerForceKick
                {
                    Reason = ForceKickReason.WorldDisconnect
                });

                log.Trace($"Error {error} occured during teleport for {Name}({CharacterId}), client will be disconnected!");
            }
        }

        private void OnTeleportToFailed(Exception ex)
        {
            Session.EnqueueMessageEncrypted(new ServerForceKick
            {
                Reason = ForceKickReason.WorldDisconnect
            });

            log.Trace(ex, $"Exception occured during teleport for {Name}({CharacterId}), client will be disconnected!");
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer""/> has finished loading and is ready to enter world.
        /// </summary>
        public void OnEnteredWorld()
        {
            // right before the loading screen is removed we can now send the actual network entity commands
            // this ensures there is no desync between the client and server caused by loading
            foreach (IGridEntity item in visibleEntities.Values)
                if (item is IWorldEntity we && we.MovementManager.RequiresSynchronisation)
                    we.MovementManager.SendNetworkEntityCommands(Session);

            Session.EnqueueMessageEncrypted(new ServerPlayerEnteredWorld());

            pendingTeleport = null;
            IsLoading = false;

            PathManager.OnEnteredWorld();

            Action callback = EnteredWorldCallback;
            EnteredWorldCallback = null;
            callback?.Invoke();
        }

        /// <summary>
        /// Invoked once, immediately after the next <see cref="OnEnteredWorld"/>, then cleared.
        /// </summary>
        public Action EnteredWorldCallback { get; set; }

        /// <summary>
        /// Used to send the current in game time to this player
        /// </summary>
        private void SendInGameTime()
        {
            uint lengthOfInGameDayInSeconds = SharedConfiguration.Instance.Get<RealmConfig>().LengthOfInGameDay;
            if (lengthOfInGameDayInSeconds == 0u)
                lengthOfInGameDayInSeconds = (uint)TimeSpan.FromHours(3.5d).TotalSeconds; // Live servers were 3.5h per in game day

            double timeOfDay = DateTime.UtcNow.Subtract(DateTime.UnixEpoch).TotalSeconds / lengthOfInGameDayInSeconds % 1;

            Session.EnqueueMessageEncrypted(new ServerTimeOfDay
            {
                TimeOfDay   = (uint)(timeOfDay * TimeSpan.FromDays(1).TotalSeconds),
                LengthOfDay = lengthOfInGameDayInSeconds
            });
        }

        /// <summary>
        /// Make <see cref="IPlayer"/> sit on provided <see cref="IWorldEntity"/>.
        /// </summary>
        public void Sit(IWorldEntity chair)
        {
            if (IsSitting)
                Unsit();

            currentChairGuid = chair.Guid;

            // TODO: Emit interactive state from the entity instance itself
            chair.EnqueueToVisible(new ServerUnitInUse
            {
                UnitId = chair.Guid,
                InUse  = true
            }, true);
            EnqueueToVisible(new ServerUnitSetChair
            {
                UnitId      = Guid,
                UnitIdChair = chair.Guid,
                WaitForUnit = false
            }, true);
        }

        /// <summary>
        /// Remove <see cref="IPlayer"/> from the <see cref="IWorldEntity"/> it is sitting on.
        /// </summary>
        public void Unsit()
        {
            if (!IsSitting)
                return;

            IWorldEntity currentChair = GetVisible<IWorldEntity>(currentChairGuid.Value);
            if (currentChair == null)
                throw new InvalidOperationException();

            // TODO: Emit interactive state from the entity instance itself
            currentChair.EnqueueToVisible(new ServerUnitInUse
            {
                UnitId = currentChair.Guid,
                InUse  = false
            }, true);
            EnqueueToVisible(new ServerUnitSetChair
            {
                UnitId      = Guid,
                UnitIdChair = 0,
                WaitForUnit = false
            }, true);

            currentChairGuid = null;
        }

        /// <summary>
        /// Show the floating action bar of the supplied <see cref="ActionBarShortcutSetEntry"/> to <see cref="IPlayer"/>.
        /// </summary>
        public void ShowFloatingActionBar(ushort shortcutSetId)
        {
            floatingActionBarSetId = shortcutSetId;

            Session.EnqueueMessageEncrypted(new ServerShowActionBar
            {
                ShortcutSet            = ShortcutSet.FloatingSpellBar,
                ActionBarShortcutSetId = shortcutSetId,
                AssociatedUnitId       = Guid
            });
        }

        /// <summary>
        /// Hide the floating action bar of the supplied <see cref="ActionBarShortcutSetEntry"/> from <see cref="IPlayer"/> if it is the one shown.
        /// </summary>
        public void HideFloatingActionBar(ushort shortcutSetId)
        {
            if (floatingActionBarSetId == 0 || floatingActionBarSetId != shortcutSetId)
                return;

            floatingActionBarSetId = 0;

            // TODO: a shortcut set 0 is guessed to hide the bar, no sniff shows how the retail server ends the bar of a spell
            Session.EnqueueMessageEncrypted(new ServerShowActionBar
            {
                ShortcutSet            = ShortcutSet.FloatingSpellBar,
                ActionBarShortcutSetId = 0,
                AssociatedUnitId       = Guid
            });
        }

        /// <summary>
        /// Returns the Spell4 of the supplied button of the floating action bar shown to <see cref="IPlayer"/> by a spell, 0 if there is none.
        /// </summary>
        public uint GetFloatingBarSpell(byte index)
        {
            if (floatingActionBarSetId == 0 || index >= 12)
                return 0u;

            ActionBarShortcutSetEntry set = GameTableManager.Instance.ActionBarShortcutSet.GetEntry(floatingActionBarSetId);
            if (set == null)
                return 0u;

            uint[] types = [set.ShortcutType00, set.ShortcutType01, set.ShortcutType02, set.ShortcutType03, set.ShortcutType04, set.ShortcutType05,
                set.ShortcutType06, set.ShortcutType07, set.ShortcutType08, set.ShortcutType09, set.ShortcutType10, set.ShortcutType11];
            uint[] objects = [set.ObjectId00, set.ObjectId01, set.ObjectId02, set.ObjectId03, set.ObjectId04, set.ObjectId05,
                set.ObjectId06, set.ObjectId07, set.ObjectId08, set.ObjectId09, set.ObjectId10, set.ObjectId11];

            return types[index] == Spell4ShortcutType ? objects[index] : 0u;
        }

        /// <summary>
        /// Send <see cref="GenericError"/> to <see cref="IPlayer"/>.
        /// </summary>
        public void SendGenericError(GenericError error)
        {
            Session.EnqueueMessageEncrypted(new ServerGenericError
            {
                Error = error
            });
        }

        /// <summary>
        /// Send message to <see cref="IPlayer"/> using the <see cref="ChatChannel.System"/> channel.
        /// </summary>
        /// <param name="text"></param>
        public void SendSystemMessage(string text)
        {
            Session.EnqueueMessageEncrypted(new ServerChat
            {
                Channel = new Channel
                {
                    ChatChannelId = ChatChannelType.System
                },
                From = new Network.World.Message.Model.Shared.Identity
                {
                    Id = 0,
                    RealmId = 0,
                },
                Text = text
            });
        }

        /// <summary>
        /// Returns whether this <see cref="IPlayer"/> is allowed to summon or be added to a mount.
        /// </summary>
        public bool CanMount()
        {
            if (pendingMount != null)
            {
                // the map adds the mount on its next update and PlatformGuid is only set once the player is seated, until then every summon cast would add another mount;
                // give up on a mount that never arrives
                if (pendingMount.Map == null && DateTime.UtcNow - pendingMountTime < TimeSpan.FromSeconds(10d))
                    return false;

                pendingMount = null;
            }

            return PlatformGuid == null && pendingTeleport == null;
        }

        /// <summary>
        /// Remember a mount that was summoned but is not on the map yet, <see cref="CanMount"/> refuses another summon until it is.
        /// </summary>
        public void SetPendingMount(IMountEntity mount)
        {
            pendingMount     = mount;
            pendingMountTime = DateTime.UtcNow;
        }

        /// <summary>
        /// Dismounts this <see cref="IPlayer"/> from a vehicle that it's attached to
        /// </summary>
        public void Dismount()
        {
            if (PlatformGuid == null)
                return;

            // the platform may be an entity that is not a vehicle (the Dominion shuttles of Camp Icefury, a platform that a player walks in: casting there threw an InvalidCastException)
            IWorldEntity platform = GetVisible<IWorldEntity>(PlatformGuid.Value);
            if (platform is IVehicleEntity vehicle && vehicle.GetPassenger(Guid) != null)
            {
                vehicle.PassengerRemove(this);
                return;
            }

            // the vehicle is gone or no longer carries the player (a platform that is not a vehicle is not one of these: the player just stands on it): without this the player stays mounted on
            // nothing and the client refuses to resurrect a dead player that is still mounted (the contribution of djjuno, NexusForever pull request 599)
            if (platform == null || platform is IVehicleEntity)
            {
                log.Debug($"{Name} dismounted from vehicle {PlatformGuid.Value}, which is gone or no longer carries them.");
                SetPlatform(null);
                SetControl(this);
            }
        }

        /// <summary>
        /// Remove all entities associated with the <see cref="IPlayer"/>
        /// </summary>
        private void DestroyDependents()
        {
            // vehicle will be removed if player is the last passenger
            Dismount();

            if (VanityPetGuid != null)
            {
                IPetEntity pet = GetVisible<IPetEntity>(VanityPetGuid.Value);
                pet?.RemoveFromMap();
                VanityPetGuid = null;
            }

            RemoveControlUnit();

            // TODO: Remove pets, scanbots
        }

        private void RemoveControlUnit()
        {
            if (ControlGuid == null || ControlGuid == Guid)
                return;

            IWorldEntity controlled = Map.GetEntity<IWorldEntity>(ControlGuid.Value);
            controlled?.RemoveFromMap();
            SetControl(this);
        }

        /// <summary>
        /// Returns the time in seconds that has past since the last <see cref="IPlayer"/> save.
        /// </summary>
        public double GetTimeSinceLastSave()
        {
            return SaveDuration - saveTimer.Time;
        }

        /// <summary>
        /// Return <see cref="Disposition"/> between <see cref="IPlayer"/> and <see cref="Faction"/>.
        /// </summary>
        public override Disposition GetDispositionTo(Faction factionId, bool primary = true)
        {
            IFactionNode targetFaction = FactionManager.Instance.GetFaction(factionId);
            if (targetFaction == null)
                throw new ArgumentException($"Invalid faction {factionId}!");

            // find disposition based on reputation level
            Disposition? dispositionFromReputation = GetDispositionFromReputation(targetFaction);
            if (dispositionFromReputation.HasValue)
                return dispositionFromReputation.Value;

            return base.GetDispositionTo(factionId, primary);
        }

        private Disposition? GetDispositionFromReputation(IFactionNode node)
        {
            if (node == null)
                return null;

            // check if current node has required reputation
            IReputation reputation = ReputationManager.GetReputation(node.FactionId);
            if (reputation != null)
                return FactionNode.GetDisposition(FactionNode.GetFactionLevel(reputation.Amount));

            // check if parent node has required reputation
            return GetDispositionFromReputation(node.Parent);
        }

        /// <summary>
        /// Add a new <see cref="CharacterFlag"/>.
        /// </summary>
        public void SetFlag(CharacterFlag flag)
        {
            Flags |= flag;
            SendCharacterFlagsUpdated();
        }

        /// <summary>
        /// Remove an existing <see cref="CharacterFlag"/>.
        /// </summary>
        public void RemoveFlag(CharacterFlag flag)
        {
            Flags &= ~flag;
            SendCharacterFlagsUpdated();
        }

        /// <summary>
        /// Returns if supplied <see cref="CharacterFlag"/> exists.
        /// </summary>
        public bool HasFlag(CharacterFlag flag)
        {
            return (Flags & flag) != 0;
        }

        /// <summary>
        /// Send <see cref="ServerCharacterFlagsUpdated"/> to client.
        /// </summary>
        public void SendCharacterFlagsUpdated()
        {
            Session.EnqueueMessageEncrypted(new ServerCharacterFlagsUpdated
            {
                Flags = flags
            });
        }

        /// <summary>
        /// Add or update <see cref="IItemVisual"/>.
        /// </summary>
        /// <remarks>
        /// Checks for <see cref="IItemVisual"/> from <see cref="ICostume"/> if equipped for the same <see cref="ItemSlot"/> and replace if necessary.
        /// </remarks>
        public override void AddVisual(IItemVisual visual)
        {
            if (CostumeManager.CostumeIndex.HasValue)
            {
                IItemVisual costumeVisual = CostumeManager.GetItemVisual(CostumeManager.CostumeIndex.Value, visual.Slot);
                if (costumeVisual != null && costumeVisual.DisplayId.HasValue)
                    visual = costumeVisual;
            }

            base.AddVisual(visual);
        }

        protected override ServerEntityVisualUpdate BuildVisualUpdate()
        {
            // TODO: note sure if this should be handled better? Should Race and Sex be on the world entity?
            // when emitting a visual update, include player specific properties
            ServerEntityVisualUpdate update = base.BuildVisualUpdate();
            update.Race = (byte)Race;
            update.Sex  = (byte)Sex;
            return update;
        }

        /// <summary>
        /// Add a <see cref="Property"/> modifier given a <see cref="ItemSlot"/> and value.
        /// </summary>
        public void AddItemProperty(Property property, ItemSlot itemSlot, float value)
        {
            if (itemProperties.TryGetValue(property, out Dictionary<ItemSlot, float> itemDict))
            {
                if (itemDict.ContainsKey(itemSlot))
                    itemDict[itemSlot] = value;
                else
                    itemDict.Add(itemSlot, value);
            }
            else
            {
                itemProperties.Add(property, new Dictionary<ItemSlot, float>
                {
                    { itemSlot, value }
                });
            }

            CalculateProperty(property);
        }

        /// <summary>
        /// Remove a <see cref="Property"/> modifier by a item that is currently affecting this <see cref="IPlayer"/>.
        /// </summary>
        public void RemoveItemProperty(Property property, ItemSlot itemSlot)
        {
            if (itemProperties.TryGetValue(property, out Dictionary<ItemSlot, float> itemDict))
                itemDict.Remove(itemSlot);

            CalculateProperty(property);
        }

        /// <summary>
        /// Calculate the primary value for <see cref="Property"/>.
        /// </summary>
        protected override void CalculatePropertyValue(IPropertyValue propertyValue)
        {
            base.CalculatePropertyValue(propertyValue);

            if (itemProperties.TryGetValue(propertyValue.Property, out Dictionary<ItemSlot, float> properties))
                foreach (float values in properties.Values)
                    propertyValue.Value += values;
        }

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> has a <see cref="Property"/> updated.
        /// </summary>
        protected override void OnPropertyUpdate(IPropertyValue propertyValue)
        {
            messagePublisher.PublishAsync(new PlayerPropertyUpdatedMessage
            {
                Identity = Identity.ToInternalIdentity(),
                Property = propertyValue.Property,
                Value    = propertyValue.Value
            }).FireAndForgetAsync();
        }

        /// <summary>
        /// Invoked when <see cref="IWorldEntity"/> has a <see cref="Stat"/> updated.
        /// </summary>
        protected override void OnStatUpdate(IStatValue statValue, float previousValue)
        {
            messagePublisher.PublishAsync(new PlayerStatUpdatedMessage
            {
                Identity = Identity.ToInternalIdentity(),
                Stat     = statValue.Stat,
                Value    = statValue.Value
            }).FireAndForgetAsync();
        }

        /// <summary>
        /// Determine if this <see cref="IPlayer"/> can attack supplied <see cref="IUnitEntity"/>.
        /// </summary>
        public override bool CanAttack(IUnitEntity target)
        {
            if (target is IPlayer player)
            {
                // an active duel always allows the participants to fight each other, regardless of PvP flags
                if (Duel != null && Duel.State == DuelState.Active && Duel.IsParticipant(player))
                    return true;

                if (player.PvPFlags == PvPFlag.Disabled)
                    return false;
            }

            return base.CanAttack(target);
        }

        /// <summary>
        /// Set the <see cref="IDuel"/> this <see cref="IPlayer"/> is currently a participant of.
        /// </summary>
        public void SetDuel(IDuel duel)
        {
            Duel = duel;
        }

        /// <summary>
        /// Set the <see cref="ITrade"/> this <see cref="IPlayer"/> is currently a participant of.
        /// </summary>
        public void SetTrade(ITrade trade)
        {
            Trade = trade;
        }

        /// <summary>
        /// Modify the health of this <see cref="IPlayer"/> by the supplied amount.
        /// </summary>
        /// <remarks>
        /// If the <see cref="DamageType"/> is <see cref="DamageType.Heal"/> amount is added to current health otherwise subtracted.
        /// </remarks>
        public override void ModifyHealth(uint amount, DamageType? type, IUnitEntity source)
        {
            // duels are non-lethal: cap the losing participant at 1 health instead of letting them actually die
            if (type != DamageType.Heal && amount >= Health
                && Duel != null && Duel.State == DuelState.Active && source is IPlayer sourcePlayer && Duel.IsParticipant(sourcePlayer))
            {
                amount = Health - 1;
                Duel.OnParticipantDefeated(this);
            }

            base.ModifyHealth(amount, type, source);

            if (type == DamageType.Heal)
                Map.PublicEventManager.UpdateStat(this, PublicEventStat.HealingReceived, amount);
            else if (type != null)
                Map.PublicEventManager.UpdateStat(this, PublicEventStat.DamageReceived, amount);

            Session.EnqueueMessageEncrypted(new ServerPlayerHealthUpdate
            {
                UnitId = Guid,
                Health = Health,
                Mask   = type switch
                {
                    DamageType.Fall      => UpdateHealthMask.FallDamage,
                    DamageType.Suffocate => UpdateHealthMask.SuffocateDamage,
                    _                    => UpdateHealthMask.None
                }
            });

            if (Health > 0 && DeathState != null)
                OnResurrection(source);
        }

        protected override void OnDeath(IUnitEntity killer)
        {
            base.OnDeath(killer);

            Dismount();
            RemoveControlUnit();

            UpdateRangeChecks();

            Map.PublicEventManager.UpdateStat(this, PublicEventStat.Deaths, 1);
            Map.OnDeath(this);
        }

        protected override void RewardKiller(IPlayer player)
        {
            // sémantique de `data` non documentée dans aucune table de jeu trouvée à ce jour - 0u est un
            // placeholder, pas une valeur confirmée. À vérifier/ajuster si une vraie donnée apparaît.
            player.QuestManager.ObjectiveUpdate(QuestObjectiveType.PvPKills, 0u, 1u);
        }

        protected void OnResurrection(IUnitEntity resurrector)
        {
            DeathState = null;
            RemoveControlUnit();

            UpdateRangeChecks();
        }
    }
}
