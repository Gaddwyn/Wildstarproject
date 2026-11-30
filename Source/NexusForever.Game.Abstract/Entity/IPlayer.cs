using System;
using System.Numerics;
using NexusForever.Database.Auth;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Account;
using NexusForever.Game.Abstract.Achievement;
using NexusForever.Game.Abstract.Challenges;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Game.Abstract.Housing;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Map.Lock;
using NexusForever.Game.Abstract.Pvp;
using NexusForever.Game.Abstract.Reward;
using NexusForever.Game.Abstract.Reputation;
using NexusForever.Game.Abstract.Trade;
using NexusForever.Game.Static.Crafting;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Option;
using NexusForever.Game.Static.PVP;
using NexusForever.Game.Static.Setting;
using NexusForever.GameTable.Model;
using NexusForever.Network.Session;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IPlayer : IUnitEntity, IDatabaseAuth, IDatabaseCharacter
    {
        IAccount Account { get; }

        Identity Identity { get; }
        ulong CharacterId { get; }
        string Name { get; }
        Sex Sex { get; set; }
        Race Race { get; set; }
        Class Class { get; }
        CharacterFlag Flags { get; set; }
        Static.PlayerPath.Path Path { get; set; }
        DateTime PathActivatedTime { get; }
        InputSets InputKeySet { get; set; }

        DateTime CreateTime { get; }
        double TimePlayedTotal { get; }
        double TimePlayedLevel { get; }
        double TimePlayedSession { get; }

        void Initialise(IGameSession session, IAccount account, CharacterModel model);

        /// <summary>
        /// Guid of the <see cref="IWorldEntity"/> that currently being controlled by the <see cref="IPlayer"/>.
        /// </summary>
        uint? ControlGuid { get; }

        /// <summary>
        /// Guid of the <see cref="IPetEntity"/> currently summoned by the <see cref="IPlayer"/>.
        /// </summary>
        uint? VanityPetGuid { get; set; }

        /// <summary>
        /// Id of the primary group that <see cref="IPlayer"/> is associated with.
        /// </summary>
        ulong GroupAssociation { get; set; }

        bool IsSitting { get; }

        /// <summary>
        /// Returns if <see cref="IPlayer"/> has premium signature subscription.
        /// </summary>
        bool SignatureEnabled { get; }

        PvPFlag PvPFlags { get; set; }

        IGameSession Session { get; }

        /// <summary>
        /// Returns if <see cref="IPlayer"/>'s client is currently in a loading screen.
        /// </summary>
        bool IsLoading { get; set; }

        IInventory Inventory { get; }
        ICurrencyManager CurrencyManager { get; }
        IPathManager PathManager { get; }
        IChallengeManager ChallengeManager { get; }
        IRewardTrackManager RewardTrackManager { get; }
        ITaxiManager TaxiManager { get; }
        IDiscoveryManager DiscoveryManager { get; }
        IHazardManager HazardManager { get; }
        ITradeskillManager TradeskillManager { get; }
        ITitleManager TitleManager { get; }
        ISpellManager SpellManager { get; }
        ICostumeManager CostumeManager { get; }
        IPetCustomisationManager PetCustomisationManager { get; }
        ICharacterKeybindingManager KeybindingManager { get; }
        IDatacubeManager DatacubeManager { get; }
        IMailManager MailManager { get; }
        IZoneMapManager ZoneMapManager { get; }
        IQuestManager QuestManager { get; }
        ICharacterAchievementManager AchievementManager { get; }
        ISupplySatchelManager SupplySatchelManager { get; }
        IXpManager XpManager { get; }
        IReputationManager ReputationManager { get; }
        IGuildManager GuildManager { get; }
        IResidenceManager ResidenceManager { get; }
        ICinematicManager CinematicManager { get; }
        ICharacterEntitlementManager EntitlementManager { get; }
        ILogoutManager LogoutManager { get; }
        IAppearanceManager AppearanceManager { get; }
        IResurrectionManager ResurrectionManager { get; }

        IVendorInfo SelectedVendorInfo { get; set; }

        /// <summary>
        /// TaxiNode id of the last taxi kiosk this player interacted with - the client's rapid transport
        /// request only carries the requested destination, never the origin, so this is how the origin is resolved.
        /// </summary>
        uint? CurrentTaxiNode { get; set; }

        /// <summary>
        /// Accumulated additive vector position for the crafting discovery mini-game currently in progress.
        /// </summary>
        Vector2 CraftingVector { get; set; }
        uint CraftingAdditiveCount { get; set; }
        TradeskillType? CraftingTradeskill { get; set; }

        /// <summary>
        /// <see cref="IDuel"/> this <see cref="IPlayer"/> is currently a participant of, if any.
        /// </summary>
        IDuel Duel { get; }

        /// <summary>
        /// Set the <see cref="IDuel"/> this <see cref="IPlayer"/> is currently a participant of.
        /// </summary>
        void SetDuel(IDuel duel);

        /// <summary>
        /// Returns whether or not this <see cref="IPlayer"/> is currently ignoring incoming duel requests.
        /// </summary>
        bool IgnoreDuelRequests { get; set; }

        /// <summary>
        /// <see cref="ITrade"/> this <see cref="IPlayer"/> is currently a participant of, if any.
        /// </summary>
        ITrade Trade { get; }

        /// <summary>
        /// Set the <see cref="ITrade"/> this <see cref="IPlayer"/> is currently a participant of.
        /// </summary>
        void SetTrade(ITrade trade);

        /// <summary>
        /// Save <see cref="IPlayer"/> to database, invoke supplied <see cref="Action"/> once save is complete.
        /// </summary>
        /// <remarks>
        /// This is a delayed save, <see cref="AuthContext"/> changes are saved first followed by <see cref="CharacterContext"/> changes.
        /// Packets for session will not be handled until save is complete.
        /// </remarks>
        void Save(Action callback = null);

        /// <summary>
        /// Save <see cref="IPlayer"/> to database.
        /// </summary>
        /// <remarks>
        /// This is an instant save, <see cref="AuthContext"/> changes are saved first followed by <see cref="CharacterContext"/> changes.
        /// This will block the calling thread until the database save is complete. 
        /// </remarks>
        void SaveDirect();

        ItemProficiency GetItemProficiencies();

        /// <summary>
        /// Set the <see cref="IWorldEntity"/> that currently being controlled by the <see cref="IPlayer"/>.
        /// </summary>
        void SetControl(IWorldEntity entity);

        /// <summary>
        /// Returns if <see cref="IPlayer"/> can teleport.
        /// </summary>
        bool CanTeleport();

        /// <summary>
        /// Bind <see cref="IPlayer"/> to the supplied bind point (transmat terminal), Recall - Transmat returns here.
        /// </summary>
        void SetBindPoint(ushort bindPointId, ushort worldId, Vector3 position);

        /// <summary>
        /// Return the world and position of the bind point, false if <see cref="IPlayer"/> has never bound.
        /// </summary>
        bool TryGetBindPoint(out ushort worldId, out Vector3 position);

        /// <summary>
        /// Return where leaving an instance takes <see cref="IPlayer"/>, where they left the open world, else their bind point, else null.
        /// </summary>
        IMapPosition GetOpenWorldReturnPosition();

        /// <summary>
        /// Return true if a kiosk of the supplied taxi node is visible and within range of <see cref="IPlayer"/>.
        /// </summary>
        bool IsNearTaxiNode(uint taxiNodeId, float range);

        /// <summary>
        /// Teleport <see cref="IPlayer"/> to supplied location.
        /// </summary>
        void TeleportTo(ushort worldId, float x, float y, float z, IMapLock mapLock = null, TeleportReason reason = TeleportReason.Relocate);

        /// <summary>
        /// Teleport <see cref="IPlayer"/> to supplied location.
        /// </summary>
        void TeleportTo(WorldEntry entry, Vector3 position, IMapLock mapLock = null, TeleportReason reason = TeleportReason.Relocate);

        /// <summary>
        /// Teleport <see cref="IPlayer"/> to supplied location.
        /// </summary>
        void TeleportTo(IMapPosition mapPosition, TeleportReason reason = TeleportReason.Relocate);

        /// <summary>
        /// Show loading screen for supplied <see cref="IMapPosition"/>.
        /// </summary>
        void ShowLoadingScreen(IMapPosition position);

        /// <summary>
        /// Teleport <see cref="IPlayer"/> to supplied location.
        /// </summary>
        void TeleportToLocal(Vector3 position, bool showLoadingScreen = true, Action<Vector3> callback = null);

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> has finished loading and is ready to enter world.
        /// </summary>
        void OnEnteredWorld();

        /// <summary>
        /// Invoked once, immediately after the next <see cref="OnEnteredWorld"/>, then cleared.
        /// </summary>
        /// <remarks>
        /// Used to defer client-facing actions (eg. queueing a cinematic) that must not be sent while the
        /// destination map/zone is still on the loading screen - queueing them immediately after
        /// <see cref="TeleportTo(NexusForever.Game.Abstract.Map.IMapPosition,NexusForever.Game.Static.Entity.TeleportReason)"/>
        /// races the client's own loading screen, since the teleport itself only completes asynchronously.
        /// </remarks>
        Action EnteredWorldCallback { get; set; }

        /// <summary>
        /// Make <see cref="IPlayer"/> sit on provided <see cref="IWorldEntity"/>.
        /// </summary>
        void Sit(IWorldEntity chair);

        /// <summary>
        /// Remove <see cref="IPlayer"/> from the <see cref="IWorldEntity"/> it is sitting on.
        /// </summary>
        void Unsit();

        void SendGenericError(GenericError error);
        void SendSystemMessage(string text);

        /// <summary>
        /// Show the floating action bar of the supplied <see cref="ActionBarShortcutSetEntry"/> to <see cref="IPlayer"/>.
        /// </summary>
        void ShowFloatingActionBar(ushort shortcutSetId);

        /// <summary>
        /// Hide the floating action bar of the supplied <see cref="ActionBarShortcutSetEntry"/> from <see cref="IPlayer"/> if it is the one shown.
        /// </summary>
        void HideFloatingActionBar(ushort shortcutSetId);

        /// <summary>
        /// Returns the Spell4 of the supplied button of the floating action bar shown to <see cref="IPlayer"/> by a spell, 0 if there is none.
        /// </summary>
        uint GetFloatingBarSpell(byte index);

        /// <summary>
        /// Returns whether this <see cref="IPlayer"/> is allowed to summon or be added to a vehicle.
        /// </summary>
        bool CanMount();

        /// <summary>
        /// Remember a mount that was summoned but is not on the map yet, <see cref="CanMount"/> refuses another summon until it is.
        /// </summary>
        void SetPendingMount(IMountEntity mount);

        /// <summary>
        /// Dismounts this <see cref="IPlayer"/> from a vehicle that it's attached to
        /// </summary>
        void Dismount();

        /// <summary>
        /// Returns the time in seconds that has past since the last <see cref="IPlayer"/> save.
        /// </summary>
        double GetTimeSinceLastSave();

        /// <summary>
        /// Add a new <see cref="CharacterFlag"/>.
        /// </summary>
        void SetFlag(CharacterFlag flag);

        /// <summary>
        /// Remove an existing <see cref="CharacterFlag"/>.
        /// </summary>
        void RemoveFlag(CharacterFlag flag);

        /// <summary>
        /// Returns if supplied <see cref="CharacterFlag"/> exists.
        /// </summary>
        bool HasFlag(CharacterFlag flag);

        void SendCharacterFlagsUpdated();

        /// <summary>
        /// Add a <see cref="Property"/> modifier given a <see cref="ItemSlot"/> and value.
        /// </summary>
        void AddItemProperty(Property property, ItemSlot itemSlot, float value);

        /// <summary>
        /// Remove a <see cref="Property"/> modifier by a item that is currently affecting this <see cref="IPlayer"/>.
        /// </summary>
        void RemoveItemProperty(Property property, ItemSlot itemSlot);
    }
}
