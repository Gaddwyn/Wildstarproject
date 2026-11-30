using System;
using System.Collections.Generic;
using System.Linq;
using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Entity.Movement;
using NexusForever.Game.Abstract.Loot;
using NexusForever.Game.Loot;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Group;
using NexusForever.Game.Static.Loot;
using NexusForever.Game.Static.Quest;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Entity.Model;
using NexusForever.Network.World.Message.Model.Loot;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Network.World.Message.Static;
using NexusForever.Shared.Game;
using NLog;
using NexusForever.Game.Abstract.Entity.Stat;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Script;
using NexusForever.Script.Template.Collection;
using Microsoft.Extensions.DependencyInjection;
using NexusForever.Shared;

namespace NexusForever.Game.Entity
{
    public class NonPlayerEntity : CreatureEntity, INonPlayerEntity
    {
        private static readonly Logger log = LogManager.GetCurrentClassLogger();

        public override EntityType Type => EntityType.NonPlayer;

        public IVendorInfo VendorInfo { get; private set; }

        public uint? TradeskillTrainerId { get; private set; }
        public uint? TradeskillStationId { get; private set; }
        public uint? TaxiNodeId { get; private set; }

        public byte QuestChecklistIdx { get; private set; }

        public bool CanLoot => lootDrops.Count > 0 || pendingRolls.Count > 0 || currentRoll != null;

        private readonly List<ILootDrop> lootDrops = new();

        // group loot state, captured once at death from whichever group had the most eligible killers on the
        // threat list - lootGroupId is 0 when the kill wasn't a qualifying group kill (solo, or fewer than 2
        // grouped killers), in which case every drop behaves exactly as free-for-all
        private ulong lootGroupId;
        private List<ulong> groupedEligibleLooterIds = new();
        private readonly Queue<ILootDrop> pendingRolls = new();
        private LootRollSession currentRoll;

        // TODO: move to configuration / per-creature respawn time (Creature2 has no respawn field mapped yet)
        private const double RespawnTimeSeconds = 30d;

        private readonly UpdateTimer respawnTimer = new(RespawnTimeSeconds, false);

        // diagnostic aid for the respawn-visibility bug (kept per user request), harmless at TRACE level
        private double nextRespawnLogThreshold;

        #region Dependency Injection

        // resolved lazily rather than constructor injected so subclasses (eg. TetherEntity) don't each have to
        // thread an IPlayerManager through their own constructors just for group loot roll messaging
        private IPlayerManager playerManager => LegacyServiceProvider.Provider.GetService<IPlayerManager>();

        public NonPlayerEntity(
            IMovementManager movementManager,
            IEntitySummonFactory entitySummonFactory,
            IStatUpdateManager<IUnitEntity> statUpdateManager,
            ISpellFactory spellFactory)
            : base(movementManager, entitySummonFactory, statUpdateManager, spellFactory)
        {
            statUpdateManager.Initialise(this);
        }

        #endregion

        public override void Update(double lastTick)
        {
            base.Update(lastTick);

            if (IsAlive)
                return;

            UpdateLootRoll(lastTick);

            respawnTimer.Update(lastTick);

            if (respawnTimer.Time <= nextRespawnLogThreshold)
            {
                log.Trace($"{Guid} (creature {CreatureId}) respawn timer at {respawnTimer.Time:F1}s remaining (ticking={respawnTimer.IsTicking}).");
                nextRespawnLogThreshold = Math.Floor(respawnTimer.Time / 5d) * 5d;
            }

            if (respawnTimer.HasElapsed)
            {
                log.Trace($"{Guid} (creature {CreatureId}) respawn timer elapsed, respawning.");
                Respawn();
            }
        }

        protected override void OnDeath(IUnitEntity killer)
        {
            // threat list (and with it, who's eligible to loot the corpse) is cleared as part of base.OnDeath()
            List<IPlayer> killers = GetKillerPlayers().ToList();

            base.OnDeath(killer);

            respawnTimer.Reset();

            nextRespawnLogThreshold = RespawnTimeSeconds;
            log.Trace($"{Guid} (creature {CreatureId}) died, respawn timer reset (elapsed={respawnTimer.HasElapsed}, ticking={respawnTimer.IsTicking}).");

            GenerateLoot(killers);
        }

        /// <summary>
        /// Revive this <see cref="INonPlayerEntity"/> at its spawn position with full health.
        /// </summary>
        private void Respawn()
        {
            respawnTimer.Pause();

            SetTarget((IWorldEntity)null);
            MovementManager.SetPosition(LeashPosition, false);

            Health = MaxHealth;
            Shield = MaxShieldCapacity;
            DeathState = null;

            lootDrops.Clear();
            pendingRolls.Clear();
            currentRoll = null;
            lootGroupId = 0;
            groupedEligibleLooterIds = new List<ulong>();

            // players who never left vision (the common case, now that CombatAI.SelectTarget no longer
            // relocates a corpse) only receive incremental Health/DeathState updates above - the client only
            // sends a full ServerEntityCreate the moment an entity enters visibleEntities (see
            // Player.AddVisible), which doesn't re-fire for someone who was watching the whole time. Resending
            // it here forces the client to redraw the entity as alive instead of staying invisible.
            EnqueueToVisible(BuildCreatePacket(false), true);
        }

        /// <summary>
        /// Roll loot for this <see cref="INonPlayerEntity"/> and immediately grant it to eligible looters.
        /// </summary>
        /// <remarks>
        /// There's no manual loot window in this game - kills grant loot straight to inventory the moment the
        /// corpse settles, no click required. <see cref="ServerLootCanLoot"/>/<see cref="LootAll"/> still exist
        /// for the leftover case (eg. bags were full at grant time) so nothing already rolled gets stranded.
        /// </remarks>
        private void GenerateLoot(IEnumerable<IPlayer> eligibleLooters)
        {
            lootDrops.Clear();
            pendingRolls.Clear();
            currentRoll = null;

            List<IPlayer> looters = eligibleLooters.ToList();
            (lootGroupId, groupedEligibleLooterIds) = DetermineLootGroup(looters);

            foreach (ILootDrop drop in GlobalLootManager.Instance.GenerateLoot(this))
            {
                if (lootGroupId != 0 && drop.Type == LootItemType.StaticItem
                    && GetEffectiveLootRule(drop.ItemId) == LootRule.NeedBeforeGreed)
                {
                    pendingRolls.Enqueue(drop);
                    continue;
                }

                lootDrops.Add(drop);
            }

            StartNextRoll();

            // notifyEmpty: false - this is the automatic grant-on-death path, no loot window was ever opened
            // for these players (ServerLootCanLoot below only fires for genuinely leftover loot), so there's
            // nothing to "close" - see LootAll's notifyEmpty remarks for why this specifically matters.
            foreach (IPlayer player in looters)
                LootAll(player, notifyEmpty: false);

            if (!CanLoot)
                return;

            foreach (IPlayer player in looters)
            {
                player.Session.EnqueueMessageEncrypted(new ServerLootCanLoot
                {
                    LootUnitId = Guid
                });
            }
        }

        /// <summary>
        /// Determine the group (if any) whose members should have group loot rules (round robin, need/greed,
        /// master looter) applied to this kill - the largest set of 2+ eligible looters sharing a common
        /// <see cref="IPlayer.GroupAssociation"/>. Killers in a smaller/other group, or not grouped at all,
        /// still loot normally (free-for-all).
        /// </summary>
        private static (ulong groupId, List<ulong> characterIds) DetermineLootGroup(List<IPlayer> looters)
        {
            var candidate = looters
                .Where(player => player.GroupAssociation != 0)
                .GroupBy(player => player.GroupAssociation)
                .OrderByDescending(group => group.Count())
                .FirstOrDefault(group => group.Count() > 1);

            if (candidate == null)
                return (0, new List<ulong>());

            return (candidate.Key, candidate.Select(player => player.CharacterId).ToList());
        }

        /// <summary>
        /// Returns the <see cref="LootRule"/> that applies to <paramref name="itemId"/> for the corpse's
        /// current loot group, based on the item's quality against the group's configured threshold.
        /// </summary>
        private LootRule GetEffectiveLootRule(uint itemId)
        {
            uint qualityId = GameTableManager.Instance.Item.GetEntry(itemId)?.ItemQualityId ?? 0u;
            return GroupLootManager.Instance.GetEffectiveLootRule(lootGroupId, qualityId);
        }

        /// <summary>
        /// Send the list of lootable items on this corpse to <paramref name="player"/>, opening their loot window.
        /// </summary>
        public void SendLootWindow(IPlayer player)
        {
            if (!CanLoot)
                return;

            var lootItems = lootDrops.Select(drop => BuildLootItem(drop)).ToList();
            if (currentRoll != null)
                lootItems.Add(BuildLootItem(currentRoll.Drop, canLoot: false));
            foreach (ILootDrop drop in pendingRolls)
                lootItems.Add(BuildLootItem(drop, canLoot: false));

            player.Session.EnqueueMessageEncrypted(new ServerLootNotify
            {
                OwnerUnitId  = player.Guid,
                ParentUnitId = Guid,
                LootItems    = lootItems
            });
        }

        /// <summary>
        /// Grant all remaining loot on this corpse to <paramref name="player"/> and clear whatever was
        /// successfully granted - if the player's bags are full, the un-granted portion stays on the corpse
        /// instead of being silently destroyed. Drops gated by round robin (not this player's turn) or master
        /// looter (this player isn't the master) are left on the corpse untouched.
        /// </summary>
        public void LootAll(IPlayer player, bool notifyEmpty = true)
        {
            if (!CanLoot)
                return;

            bool isGroupLoot = lootGroupId != 0 && groupedEligibleLooterIds.Contains(player.CharacterId);

            var remaining = new List<ILootDrop>();

            foreach (ILootDrop drop in lootDrops)
            {
                bool advanceRoundRobin = false;

                if (isGroupLoot && drop.Type == LootItemType.StaticItem)
                {
                    if (!CanPlayerTakeUnderGroupRule(player, drop, out advanceRoundRobin))
                    {
                        remaining.Add(drop);
                        continue;
                    }
                }

                uint notGranted = GrantLootDrop(player, drop);
                if (notGranted > 0)
                {
                    remaining.Add(new LootDrop(drop.Type, drop.ItemId, notGranted));
                    continue;
                }

                if (advanceRoundRobin)
                    GroupLootManager.Instance.AdvanceRoundRobin(lootGroupId);

                player.Session.EnqueueMessageEncrypted(new ServerLootGrant
                {
                    OwnerUnitId  = Guid,
                    LooterUnitId = player.Guid,
                    LootItem     = BuildLootItem(drop)
                });
            }

            lootDrops.Clear();
            lootDrops.AddRange(remaining);

            if (!CanLoot && notifyEmpty)
            {
                player.Session.EnqueueMessageEncrypted(new ServerLootRemove
                {
                    OwnerUnitId = Guid
                });
            }
        }

        /// <summary>
        /// Returns whether <paramref name="player"/> is allowed to take <paramref name="drop"/> under the
        /// corpse's active group loot rule (round robin turn order, master looter). Free-for-all and any drop
        /// outside a qualifying group kill always returns true.
        /// </summary>
        private bool CanPlayerTakeUnderGroupRule(IPlayer player, ILootDrop drop, out bool advanceRoundRobin)
        {
            advanceRoundRobin = false;

            switch (GetEffectiveLootRule(drop.ItemId))
            {
                case LootRule.RoundRobin:
                    if (!GroupLootManager.Instance.IsRoundRobinTurn(lootGroupId, player.CharacterId, groupedEligibleLooterIds))
                        return false;
                    advanceRoundRobin = true;
                    return true;
                case LootRule.Master:
                    ulong? master = GroupLootManager.Instance.GetMasterLooter(lootGroupId);
                    return !master.HasValue || master.Value == player.CharacterId;
                default:
                    return true;
            }
        }

        /// <summary>
        /// Record <paramref name="player"/>'s Need/Greed/Pass response to the corpse's current roll, if any.
        /// </summary>
        public void HandleLootRollAction(IPlayer player, LootRollAction action)
        {
            if (currentRoll == null || !currentRoll.EligibleCharacterIds.Contains(player.CharacterId))
                return;

            if (currentRoll.Responses.ContainsKey(player.CharacterId))
                return;

            currentRoll.Responses[player.CharacterId] = action;
            if (action != LootRollAction.Pass)
            {
                int baseRoll = Random.Shared.Next(1, 101);
                currentRoll.RollValues[player.CharacterId] = action == LootRollAction.Need ? baseRoll + 100 : baseRoll;
            }

            var rollMessage = new ServerLootRoll
            {
                LootUnitId = Guid,
                Roller     = BuildIdentity(player.CharacterId),
                ItemId     = currentRoll.Drop.ItemId,
                Action     = action
            };

            foreach (ulong characterId in currentRoll.EligibleCharacterIds)
                playerManager.GetPlayer(characterId)?.Session.EnqueueMessageEncrypted(rollMessage);
        }

        private void UpdateLootRoll(double lastTick)
        {
            if (currentRoll == null)
                return;

            currentRoll.Update(lastTick);
            if (!currentRoll.IsComplete)
                return;

            ResolveCurrentRoll();
            StartNextRoll();
        }

        private void StartNextRoll()
        {
            if (currentRoll != null || pendingRolls.Count == 0)
                return;

            currentRoll = new LootRollSession(pendingRolls.Dequeue(), groupedEligibleLooterIds);
        }

        private void ResolveCurrentRoll()
        {
            LootRollSession roll = currentRoll;
            currentRoll = null;

            ulong? winnerId = null;
            int winnerValue = 0;
            foreach (ulong characterId in roll.EligibleCharacterIds)
            {
                if (!roll.RollValues.TryGetValue(characterId, out int value))
                    continue;

                if (winnerId == null || value > winnerValue)
                {
                    winnerId    = characterId;
                    winnerValue = value;
                }
            }

            var otherRolls = new List<ServerLootWinner.LootRoll>();
            foreach (ulong characterId in roll.EligibleCharacterIds)
            {
                if (characterId == winnerId)
                    continue;

                roll.RollValues.TryGetValue(characterId, out int value);
                otherRolls.Add(new ServerLootWinner.LootRoll
                {
                    Identity = BuildIdentity(characterId),
                    Value    = (uint)value
                });
            }

            var winnerMessage = new ServerLootWinner
            {
                LootUnitId = Guid,
                ItemId     = roll.Drop.ItemId,
                WinningRoll = new ServerLootWinner.LootRoll
                {
                    Identity = winnerId.HasValue ? BuildIdentity(winnerId.Value) : new Identity(),
                    Value    = winnerId.HasValue ? (uint)winnerValue : 0u
                },
                OtherRolls = otherRolls
            };

            foreach (ulong characterId in roll.EligibleCharacterIds)
                playerManager.GetPlayer(characterId)?.Session.EnqueueMessageEncrypted(winnerMessage);

            // everyone passed, or the winner disconnected before the item could be granted - return it to the
            // general pool so any remaining eligible looter can take it normally instead of losing it
            IPlayer winner = winnerId.HasValue ? playerManager.GetPlayer(winnerId.Value) : null;
            if (winner == null)
            {
                lootDrops.Add(roll.Drop);
                return;
            }

            uint notGranted = GrantLootDrop(winner, roll.Drop);
            if (notGranted > 0)
            {
                lootDrops.Add(new LootDrop(roll.Drop.Type, roll.Drop.ItemId, notGranted));
                return;
            }

            winner.Session.EnqueueMessageEncrypted(new ServerLootGrant
            {
                OwnerUnitId  = Guid,
                LooterUnitId = winner.Guid,
                LootItem     = BuildLootItem(roll.Drop)
            });
        }

        private static Identity BuildIdentity(ulong characterId)
        {
            return new Identity
            {
                Id      = characterId,
                RealmId = RealmContext.Instance.RealmId
            };
        }

        /// <summary>
        /// Grant a single loot drop to <paramref name="player"/>. Returns the portion of the drop's amount
        /// that couldn't be granted (eg. bags full) so the caller can leave it on the corpse.
        /// </summary>
        private uint GrantLootDrop(IPlayer player, ILootDrop drop)
        {
            switch (drop.Type)
            {
                case LootItemType.Cash:
                    player.CurrencyManager.CurrencyAddAmount((CurrencyType)drop.ItemId, drop.Amount, true);
                    return 0u;
                case LootItemType.StaticItem:
                    uint notGranted = player.Inventory.ItemCreate(InventoryLocation.Inventory, drop.ItemId, drop.Amount, ItemUpdateReason.Loot);
                    if (notGranted == 0u && IsBindOnPickup(drop.ItemId))
                    {
                        player.Session.EnqueueMessageEncrypted(new ServerLootBindOnPickup
                        {
                            LootUnitId = Guid
                        });
                    }
                    return notGranted;
                case LootItemType.VirtualItem:
                    // tracked purely as quest progress, not a real inventory item - same mechanism used
                    // throughout Everstar Grove's VirtualCollect-type objectives
                    player.QuestManager.ObjectiveUpdate(QuestObjectiveType.VirtualCollect, drop.ItemId, drop.Amount);
                    return 0u;
                case LootItemType.Spell:
                case LootItemType.AdventureSpell:
                    // ItemId here is the Spell4BaseId being unlocked - AddSpell throws if already known/invalid,
                    // neither of which should leave the drop stuck on the corpse
                    if (player.SpellManager.GetSpell(drop.ItemId) == null)
                        player.SpellManager.AddSpell(drop.ItemId);
                    return 0u;
                default:
                    // AltTable, CurrencyExchange, AccountItem, AccountCurrency - not implemented yet, treat as
                    // granted rather than leaving an ungrantable drop stuck on the corpse forever
                    return 0u;
            }
        }

        /// <summary>
        /// Returns whether the supplied Item2Id binds to the looter as soon as it's picked up.
        /// </summary>
        /// <remarks>
        /// Item2Entry.BindFlags is an undocumented raw client value; 1 = bind on pickup is inferred from its
        /// distribution across the item catalogue (a distinct, much rarer category than bind on equip) rather
        /// than confirmed client-side documentation.
        /// </remarks>
        private static bool IsBindOnPickup(uint itemId)
        {
            return GameTableManager.Instance.Item.GetEntry(itemId)?.BindFlags == 1u;
        }

        private LootItem BuildLootItem(ILootDrop drop, bool canLoot = true)
        {
            uint qualityId = 0u;
            if (drop.Type == LootItemType.StaticItem)
                qualityId = GameTableManager.Instance.Item.GetEntry(drop.ItemId)?.ItemQualityId ?? 0u;

            return new LootItem
            {
                LootUnitId     = Guid,
                Type           = drop.Type,
                ItemId         = drop.ItemId,
                Amount         = drop.Amount,
                CanLoot        = canLoot,
                ItemQuality2Id = qualityId
            };
        }

        public override void Initialise(ICreatureInfo creatureInfo, EntityModel model)
        {
            base.Initialise(creatureInfo, model);

            QuestChecklistIdx = model.QuestChecklistIdx;

            if (model.EntityVendor != null)
            {
                CreateFlags |= EntityCreateFlag.HasInteractionPrereq;
                VendorInfo = new VendorInfo(model);
            }

            // trainer/station identity lives on the static Creature2 entry, not per-placement data - the
            // client already has its own copy of Creature2.tbl and derives interactability from it locally,
            // we only need these to validate incoming trainer/craft interactions server-side
            Creature2Entry creature2Entry = GameTableManager.Instance.Creature2.GetEntry(CreatureId);
            if (creature2Entry?.TradeSkillIdTrainer > 0)
                TradeskillTrainerId = creature2Entry.TradeSkillIdTrainer;
            if (creature2Entry?.TradeSkillIdStation > 0)
                TradeskillStationId = creature2Entry.TradeSkillIdStation;
            if (creature2Entry?.TaxiNodeId > 0)
                TaxiNodeId = creature2Entry.TaxiNodeId;
        }

        protected override IEntityModel BuildEntityModel()
        {
            return new NonPlayerEntityModel
            {
                CreatureId = CreatureId,
                QuestChecklistIdx = QuestChecklistIdx
            };
        }

        /// <summary>
        /// Initialise <see cref="IScriptCollection"/> for <see cref="INonPlayerEntity"/>.
        /// </summary>
        protected override void InitialiseScriptCollection(List<string> names)
        {
            scriptCollection = ScriptManager.Instance.InitialiseOwnedCollection<INonPlayerEntity>(this);
            ScriptManager.Instance.InitialiseEntityScripts<INonPlayerEntity>(scriptCollection, this, names);

            // the overwhelming majority of creatures have no dedicated script at all - only a handful of named
            // encounters do - which previously left them with zero behaviour, unable to react in any way to
            // being attacked. Fall back to a generic combat AI instead; it no-ops for creatures that aren't
            // hostile to whoever damaged/approached them, so this is safe for passive/vendor/quest creatures too
            if (!scriptCollection.Any())
                ScriptManager.Instance.InitialiseEntityScripts<INonPlayerEntity>(scriptCollection, this, ["DefaultCombatAIEntityScript"]);
        }

        /// <summary>
        /// Calculate default property value for supplied <see cref="Property"/>.
        /// </summary>
        /// <remarks>
        /// Default property values are not sent to the client, they are also calculated by the client and are replaced by any property updates.
        /// </remarks>
        protected override float CalculateDefaultProperty(Property property)
        {
            float value = base.CalculateDefaultProperty(property);

            if (CreatureInfo.ArcheTypeEntry != null)
                value *= CreatureInfo.ArcheTypeEntry.UnitPropertyMultiplier[(uint)property];

            if (CreatureInfo.DifficultyEntry != null)
                value *= CreatureInfo.DifficultyEntry.UnitPropertyMultiplier[(uint)property];

            if (CreatureInfo.TierEntry != null)
                value *= CreatureInfo.TierEntry.UnitPropertyMultiplier[(uint)property];

            return value;
        }
    }
}
