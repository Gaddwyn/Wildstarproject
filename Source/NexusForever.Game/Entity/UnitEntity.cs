using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Movement;
using NexusForever.Game.Abstract.Entity.Stat;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Game.Abstract.Spell.Proc;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Combat;
using NexusForever.Game.Combat.CrowdControl;
using NexusForever.Game.Static;
using NexusForever.Game.Static.Achievement;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.Reputation;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Model.Shared;
using NexusForever.Network.World.Message.Static;
using NexusForever.Script;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Collection;
using NexusForever.Shared;
using NexusForever.Network.World.Message.Model.Spell;

namespace NexusForever.Game.Entity
{
    public abstract class UnitEntity : WorldEntity, IUnitEntity
    {
        public float HitRadius { get; protected set; } = 1f;

        /// <summary>
        /// Guid of the <see cref="IUnitEntity"/> currently targeted.
        /// </summary>
        public uint? TargetGuid { get; private set; }

        /// <summary>
        /// Determines whether or not this <see cref="IUnitEntity"/> is alive.
        /// </summary>
        public bool IsAlive => Health > 0u && deathState == null;

        protected EntityDeathState? DeathState
        {
            get => deathState;
            set
            {
                deathState = value;

                if (deathState is null or EntityDeathState.JustDied)
                {
                    EnqueueToVisible(new ServerEntityDeathState
                    {
                        UnitId    = Guid,
                        Dead      = !IsAlive,
                        Reason    = 0, // client does nothing with this value
                        RezHealth = IsAlive ? Health : 0u
                    }, true);
                }
            }
        }

        private EntityDeathState? deathState;

        /// <summary>
        /// Determines whether or not this <see cref="IUnitEntity"/> is in combat.
        /// </summary>
        public bool InCombat
        {
            get => inCombat;
            private set
            {
                if (inCombat == value)
                    return;

                inCombat = value;

                EnqueueToVisible(new ServerUnitEnteredCombat
                {
                    UnitId   = Guid,
                    InCombat = value
                }, true);
            }
        }

        private bool inCombat;

        public IThreatManager ThreatManager { get; private set; }
        public IProcManager ProcManager { get; private set; }
        public ICrowdControlManager CrowdControlManager { get; private set; }

        private IStatUpdateManager statUpdateManager;

        private readonly List<ISpell> pendingSpells = [];
        private readonly Dictionary<uint, ISpell> spells = [];

        private readonly Dictionary<Property, Dictionary</*spell4Id*/uint, ISpellPropertyModifier>> spellProperties = [];

        #region Dependency Injection

        private readonly ISpellFactory spellFactory;

        public UnitEntity(IMovementManager movementManager,
            IEntitySummonFactory entitySummonFactory,
            IStatUpdateManager statUpdateManager,
            ISpellFactory spellFactory)
            : base(movementManager, entitySummonFactory)
        {
            this.statUpdateManager = statUpdateManager;
            this.spellFactory      = spellFactory;

            // TODO: find a better way to initialise unit managers...
            ThreatManager = new ThreatManager(this);
            ProcManager   = LegacyServiceProvider.Provider.GetService<IProcManager>();
            ProcManager.Initialise(this);
            CrowdControlManager = LegacyServiceProvider.Provider.GetService<ICrowdControlManager>();
            CrowdControlManager.Initialise(this);

            InitialiseHitRadius();
        }

        #endregion

        public override void Dispose()
        {
            base.Dispose();

            foreach (ISpell spell in spells.Values)
                spell.Dispose();
        }

        private void InitialiseHitRadius()
        {
            if (CreatureInfo?.ModelEntry != null)
                HitRadius = CreatureInfo.ModelEntry.HitRadius * CreatureInfo.Entry.ModelScale;
        }

        public override void Update(double lastTick)
        {
            base.Update(lastTick);

            // new spells can be added during updates
            // we need a pending queue to prevent issues with iterating over the spell dictionary
            foreach (ISpell spell in pendingSpells)
                spells.Add(spell.CastingId, spell);

            pendingSpells.Clear();

            foreach (ISpell spell in spells.Values)
            {
                spell.Update(lastTick);
                spell.LateUpdate(lastTick);
                if (spell.IsFinished)
                    spells.Remove(spell.CastingId);
            }

            statUpdateManager.Update(lastTick);

            ProcManager.Update(lastTick);
        }

        public override ServerEntityCreate BuildCreatePacket(bool initialCommands)
        {
            ServerEntityCreate entityCreate = base.BuildCreatePacket(initialCommands);

            foreach (ISpell spell in spells.Values)
            {
                SpellInit spellInit = spell.BuildSpellInit();
                entityCreate.SpellInitData.Add(spellInit);
            }

            // TODO
            // entityCreate.CurrentSpellUniqueId

            return entityCreate;
        }

        /// <summary>
        /// Initialise <see cref="IScriptCollection"/> for <see cref="IUnitEntity"/>.
        /// </summary>
        protected override void InitialiseScriptCollection(List<string> names)
        {
            scriptCollection = ScriptManager.Instance.InitialiseOwnedCollection<IUnitEntity>(this);
            ScriptManager.Instance.InitialiseEntityScripts<IUnitEntity>(scriptCollection, this, names);
        }

        /// <summary>
        /// Remove tracked <see cref="IGridEntity"/> that is no longer in vision range.
        /// </summary>
        protected override void RemoveVisible(IGridEntity entity)
        {
            if (entity.Guid == TargetGuid)
                SetTarget((IWorldEntity)null);

            ThreatManager.RemoveHostile(entity.Guid);

            base.RemoveVisible(entity);
        }

        /// <summary>
        /// Add a <see cref="Property"/> modifier given a Spell4Id and <see cref="ISpellPropertyModifier"/> instance.
        /// </summary>
        public void AddSpellModifierProperty(ISpellPropertyModifier spellModifier, uint spell4Id)
        {
            if (spellProperties.TryGetValue(spellModifier.Property, out Dictionary<uint, ISpellPropertyModifier> spellDict))
            {
                if (spellDict.ContainsKey(spell4Id))
                    spellDict[spell4Id] = spellModifier;
                else
                    spellDict.Add(spell4Id, spellModifier);
            }
            else
            {
                spellProperties.Add(spellModifier.Property, new Dictionary<uint, ISpellPropertyModifier>
                {
                    { spell4Id, spellModifier }
                });
            }

            CalculateProperty(spellModifier.Property);
        }

        /// <summary>
        /// Remove a <see cref="Property"/> modifier by a Spell that is currently affecting this <see cref="IUnitEntity"/>.
        /// </summary>
        public void RemoveSpellProperty(Property property, uint spell4Id)
        {
            if (spellProperties.TryGetValue(property, out Dictionary<uint, ISpellPropertyModifier> spellDict))
                spellDict.Remove(spell4Id);

            CalculateProperty(property);
        }

        /// <summary>
        /// Return all <see cref="IPropertyModifier"/> for this <see cref="IUnitEntity"/>'s <see cref="Property"/>
        /// </summary>
        private IEnumerable<ISpellPropertyModifier> GetSpellPropertyModifiers(Property property)
        {
            return spellProperties.ContainsKey(property) ? spellProperties[property].Values : Enumerable.Empty<ISpellPropertyModifier>();
        }

        protected override void CalculatePropertyValue(IPropertyValue propertyValue)
        {
            base.CalculatePropertyValue(propertyValue);

            // Run through spell adjustments first because they could adjust base properties
            // dataBits01 appears to be some form of Priority or Math Operator
            foreach (ISpellPropertyModifier spellModifier in GetSpellPropertyModifiers(propertyValue.Property)
                .OrderByDescending(s => s.Priority))
            {
                foreach (IPropertyModifier alteration in spellModifier.Alterations)
                {
                    // TODO: Add checks to ensure we're not modifying FlatValue and Percentage in the same effect?
                    switch (alteration.ModType)
                    {
                        case ModType.FlatValue:
                        case ModType.LevelScale:
                            propertyValue.Value += alteration.GetValue(Level);
                            break;
                        case ModType.Percentage:
                            propertyValue.Value *= alteration.GetValue();
                            break;
                    }
                }
            }

            if (propertyValue.Property == Property.InterruptArmorThreshold)
                propertyValue.Value += CrowdControlManager.GetTemporaryInterruptArmour();
        }

        /// Checks if this <see cref="IUnitEntity"/> is currently casting a spell.
        /// </summary>
        /// <returns></returns>
        public bool IsCasting()
        {
            foreach (ISpell spell in spells.Values)
                if (spell.IsCasting)
                    return true;

            return false;
        }

        /// <summary>
        /// Return <see cref="ISpell"/> with the supplied casting id.
        /// </summary>
        public ISpell GetSpell(uint castingId)
        {
            return spells.TryGetValue(castingId, out ISpell spell) ? spell : null;
        }

        /// <summary>
        /// Return <see cref="ISpell"/> with the supplied spell id.
        /// </summary>
        public ISpell GetSpellBySpellId(uint spellId)
        {
            // the same spell can legitimately be active more than once (eg. recast while a previous cast is still running),
            // SingleOrDefault threw in that case and aborted effects such as SpellForceRemove
            return spells.Values.FirstOrDefault(s => s.Spell4Id == spellId);
        }

        /// <summary>
        /// Return <see cref="ISpell"/> with the supplied base spell id.
        /// </summary>
        public ISpell GetSpellByBaseSpellId(uint baseSpellId)
        {
            return spells.Values.SingleOrDefault(s => s.Parameters.SpellInfo.BaseInfo.Entry.Id == baseSpellId);
        }

        /// <summary>
        /// Return a collection of <see cref="ISpell"/> that are part of the supplied spell group id.
        /// </summary>
        public IEnumerable<ISpell> GetSpellsByGroupId(uint spellGroupId)
        {
            foreach (ISpell spell in spells.Values)
                if (spell.Parameters.SpellInfo.SpellGroups.Contains(spellGroupId))
                    yield return spell;
        }

        /// <summary>
        /// Return a collection of <see cref="ISpell"/> that are applying the supplied <see cref="SpellEffectType"/> to entity.
        /// </summary>
        public IEnumerable<ISpell> GetSpellsByEffect(SpellEffectType type)
        {
            foreach (ISpell spell in spells.Values)
            {
                ISpellTargetInfo target = spell.GetTarget(this);
                if (target == null)
                    continue;

                if (target.GetEffectsByType(type).Any())
                    yield return spell;
            }
        }

        /// <summary>
        /// Check if this <see cref="IUnitEntity"/> has a spell active with the provided <see cref="Spell4Entry"/> Id
        /// </summary>
        public bool HasSpell(uint spell4Id, out ISpell spell, bool isCasting = false)
        {
            spell = spells.Values.FirstOrDefault(i => i.IsCasting == isCasting && !i.IsFinished && i.Spell4Id == spell4Id);
            return spell != null;
        }

        /// <summary>
        /// Check if this <see cref="IUnitEntity"/> has a spell active with the provided <see cref="CastMethod"/>
        /// </summary>
        public bool HasSpell(CastMethod castMethod, out ISpell spell)
        {
            spell = spells.Values.FirstOrDefault(i => !i.IsCasting && !i.IsFinished && i.CastMethod == castMethod);
            return spell != null;
        }

        /// <summary>
        /// Check if this <see cref="IUnitEntity"/> has a spell active with the provided <see cref="Func"/> predicate.
        /// </summary>
        public bool HasSpell(Func<ISpell, bool> predicate, out ISpell spell)
        {
            spell = spells.Values.FirstOrDefault(predicate);
            return spell != null;
        }

        /// <summary>
        /// Cast a <see cref="ISpell"/> with the supplied spell id and <see cref="ISpellParameters"/>.
        /// </summary>
        public void CastSpell<T>(T spell4Id, ISpellParameters parameters) where T : Enum
        {
            CastSpell(spell4Id.As<T, uint>(), parameters);
        }

        /// <summary>
        /// Cast a <see cref="ISpell"/> with the supplied spell id and <see cref="ISpellParameters"/>.
        /// </summary>
        public void CastSpell(uint spell4Id, ISpellParameters parameters)
        {
            if (parameters == null)
                throw new ArgumentNullException();

            Spell4Entry spell4Entry = GameTableManager.Instance.Spell4.GetEntry(spell4Id);
            if (spell4Entry == null)
                throw new ArgumentOutOfRangeException();

            CastSpell(spell4Entry.Spell4BaseIdBaseSpell, (byte)spell4Entry.TierIndex, parameters);
        }

        /// <summary>
        /// Cast a <see cref="ISpell"/> with the supplied spell base id, tier and <see cref="ISpellParameters"/>.
        /// </summary>
        public void CastSpell(uint spell4BaseId, byte tier, ISpellParameters parameters)
        {
            if (parameters == null)
                throw new ArgumentNullException();

            ISpellBaseInfo spellBaseInfo = LegacyServiceProvider.Provider.GetService<ISpellInfoManager>().GetSpellBaseInfo(spell4BaseId);
            if (spellBaseInfo == null)
                throw new ArgumentOutOfRangeException();

            ISpellInfo spellInfo = spellBaseInfo.GetSpellInfo(tier);
            if (spellInfo == null)
                throw new ArgumentOutOfRangeException();

            parameters.SpellInfo = spellInfo;
            CastSpell(parameters);
        }

        /// <summary>
        /// Cast a <see cref="ISpell"/> with the supplied <see cref="ISpellParameters"/>.
        /// </summary>
        public void CastSpell(ISpellParameters parameters)
        {
            if (!IsAlive)
                return;

            if (parameters == null)
                throw new ArgumentNullException();

            if (DisableManager.Instance.IsDisabled(DisableType.BaseSpell, parameters.SpellInfo.BaseInfo.Entry.Id))
            {
                if (this is IPlayer player)
                    player.SendSystemMessage($"Unable to cast base spell {parameters.SpellInfo.BaseInfo.Entry.Id} because it is disabled.");
                return;
            }

            if (DisableManager.Instance.IsDisabled(DisableType.Spell, parameters.SpellInfo.Entry.Id))
            {
                if (this is IPlayer player)
                    player.SendSystemMessage($"Unable to cast spell {parameters.SpellInfo.Entry.Id} because it is disabled.");
                return;
            }

            if (parameters.UserInitiatedSpellCast)
            {
                if (this is IPlayer player)
                    player.Dismount();
            }

            CastMethod castMethod = (CastMethod)parameters.SpellInfo.BaseInfo.Entry.CastMethod;
            if (parameters.ClientSideInteraction != null)
                castMethod = CastMethod.ClientSideInteraction;

            ISpell spell = spellFactory.CreateSpell(castMethod);
            if (spell == null)
                throw new ArgumentNullException();

            spell.Initialise(this, parameters);
            if (!spell.Cast())
                return;

            // Don't store spell if it failed to initialise
            if (spell.IsFailed)
                return;

            pendingSpells.Add(spell);
        }

        /// <summary>
        /// Cancel any <see cref="ISpell"/>'s that are interrupted by movement.
        /// </summary>
        public void CancelSpellsOnMove()
        {
            foreach (ISpell spell in spells.Values)
                if (spell.IsMovingInterrupted() && spell.IsCasting)
                    spell.CancelCast(CastResult.CasterMovement);
        }

        /// <summary>
        /// Cancel an <see cref="ISpell"/> based on its casting id.
        /// </summary>
        /// <param name="castingId">Casting ID of the spell to cancel</param>
        public void CancelSpellCast(uint castingId)
        {
            ISpell spell = spells.Values.SingleOrDefault(s => s.CastingId == castingId);
            spell?.CancelCast(CastResult.SpellCancelled);
        }

        /// <summary>
        /// Returns an active <see cref="ISpell"/> that is affecting this <see cref="IUnitEntity"/>
        /// </summary>
        public ISpell GetActiveSpell(Func<ISpell, bool> func)
        {
            return spells.Values.FirstOrDefault(func);
        }

        /// <summary>
        /// Determine if this <see cref="IUnitEntity"/> can attack supplied <see cref="IUnitEntity"/>.
        /// </summary>
        public virtual bool CanAttack(IUnitEntity target)
        {
            if (!IsAlive)
                return false;

            if (!target.IsValidAttackTarget(this) || !IsValidAttackTarget(target))
                return false;

            return GetDispositionTo(target.Faction1) < Disposition.Friendly;
        }

        /// <summary>
        /// Returns whether or not this <see cref="IUnitEntity"/> is an attackable target for supplied <see cref="IUnitEntity"/>.
        /// </summary>
        public virtual bool IsValidAttackTarget(IUnitEntity attacker)
        {
            // TODO: Expand on this. There's bound to be flags or states that should prevent an entity from being attacked.
            return (this is IPlayer or INonPlayerEntity);
        }

        /// <summary>
        /// Deal damage to this <see cref="IUnitEntity"/> from the supplied <see cref="IUnitEntity"/>.
        /// </summary>
        public void TakeDamage(IUnitEntity attacker, IDamageDescription damageDescription)
        {
            if (!IsAlive || !attacker.IsAlive || attacker == this)
                return;

            // TODO: Calculate Threat properly
            ThreatManager.UpdateThreat(attacker, (int)damageDescription.RawDamage);

            uint healthBefore = Health;
            uint shieldBefore = Shield;

            Shield -= damageDescription.ShieldAbsorbAmount;
            ModifyHealth(damageDescription.AdjustedDamage, damageDescription.DamageType, attacker);

            // diagnostic for creatures that seem not to take damage (health/shield before and after, raw and adjusted damage)
            Microsoft.Extensions.Logging.ILogger combatLog = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions
                .GetService<Microsoft.Extensions.Logging.ILoggerFactory>(LegacyServiceProvider.Provider)?.CreateLogger("CombatDamage");
            if (combatLog != null)
                Microsoft.Extensions.Logging.LoggerExtensions.LogTrace(combatLog, $"Damage {attacker.Guid} -> {Guid} (creature {(this as IWorldEntity)?.CreatureId}, level {Level}): raw {damageDescription.RawDamage}, adjusted {damageDescription.AdjustedDamage}, shield absorbed {damageDescription.ShieldAbsorbAmount}, health {healthBefore}->{Health}/{MaxHealth}, shield {shieldBefore}->{Shield}/{MaxShieldCapacity}.");
        }

        /// <summary>
        /// Modify the health of this <see cref="IUnitEntity"/> by the supplied amount.
        /// </summary>
        /// <remarks>
        /// If the <see cref="DamageType"/> is <see cref="DamageType.Heal"/> amount is added to current health otherwise subtracted.
        /// </remarks>
        public virtual void ModifyHealth(uint amount, DamageType? type, IUnitEntity source)
        {
            long newHealth = Health;
            if (type is DamageType.Heal or null)
                newHealth += amount;
            else
                newHealth -= amount;

            Health = (uint)Math.Clamp(newHealth, 0u, MaxHealth);

            scriptCollection?.Invoke<IUnitScript>(s => s.OnHealthChange(source, amount, type));

            if (Health == 0)
                OnDeath(source);
        }

        /// <summary>
        /// Cancel this <see cref="IUnitEntity"/>'s active cast, if any, as the result of being countered/interrupted by <paramref name="source"/>.
        /// </summary>
        public void SpellCountered(IUnitEntity source)
        {
            foreach (ISpell spell in spells.Values.Concat(pendingSpells))
                if (spell.IsCasting)
                    spell.CancelCast(CastResult.SpellCountered);

            scriptCollection?.Invoke<IUnitScript>(s => s.OnSpellCountered(source));
        }

        protected virtual void OnDeath(IUnitEntity killer)
        {
            DeathState = EntityDeathState.JustDied;

            foreach (ISpell spell in spells.Values)
            {
                if (spell.IsCasting)
                    spell.CancelCast(CastResult.CasterCannotBeDead);
            }

            GenerateRewards(killer);
            // TODO: schedule respawn

            ThreatManager.ClearThreatList();
            MovementManager.Finalise();

            scriptCollection?.Invoke<IUnitScript>(s => s.OnDeath());

            deathState = EntityDeathState.Dead;
        }

        private void GenerateRewards(IUnitEntity killer)
        {
            foreach (uint targetGroupId in AssetManager.Instance.GetTargetGroupsForCreatureId(CreatureId) ?? Enumerable.Empty<uint>())
                Map.PublicEventManager.UpdateObjective(PublicEventObjectiveType.KillTargetGroup, targetGroupId, 1);

            // reward public event kill stat to player that landed the killing blow
            if (killer is IPlayer killerPlayer)
                Map.PublicEventManager.UpdateStat(killerPlayer, PublicEventStat.Kills, 1);

            foreach (IPlayer hostilePlayer in GetKillerPlayers())
                RewardKiller(hostilePlayer);
        }

        /// <summary>
        /// Returns all <see cref="IPlayer"/>'s on this <see cref="IUnitEntity"/>'s threat list, eligible for kill rewards.
        /// </summary>
        /// <remarks>
        /// Must be called before <see cref="IThreatManager.ClearThreatList"/> runs as part of <see cref="OnDeath"/>.
        /// </remarks>
        protected IEnumerable<IPlayer> GetKillerPlayers()
        {
            foreach (IHostileEntity hostile in ThreatManager)
            {
                IUnitEntity entity = GetVisible<IUnitEntity>(hostile.HatedUnitId);
                if (entity is IPlayer player)
                    yield return player;
            }
        }

        protected virtual void RewardKiller(IPlayer player)
        {
            player.QuestManager.ObjectiveUpdate(QuestObjectiveType.KillCreature, CreatureId, 1u);
            player.QuestManager.ObjectiveUpdate(QuestObjectiveType.KillCreature2, CreatureId, 1u);
            player.ChallengeManager.OnKill(this);
            scriptCollection?.Invoke<IUnitScript>(s => s.OnKillReward(player));

            // the achievements of a kill ("Firestorm Defeated!", 1724: defeat the Firestorm Tank, found with a video of it: the achievement is the reward of the event)
            player.AchievementManager.CheckAchievements(player, AchievementType.KillCreatureEntry, CreatureId);

            foreach (uint targetGroupId in AssetManager.Instance.GetTargetGroupsForCreatureId(CreatureId) ?? Enumerable.Empty<uint>())
            {
                player.QuestManager.ObjectiveUpdate(QuestObjectiveType.KillTargetGroup, targetGroupId, 1u);
                player.QuestManager.ObjectiveUpdate(QuestObjectiveType.KillTargetGroups, targetGroupId, 1u);
                player.AchievementManager.CheckAchievements(player, AchievementType.KillCreatureGroup, targetGroupId);
            }

            uint xp = CalculateKillXp(player);
            if (xp > 0u)
                player.XpManager.GrantXp(xp, ExpReason.KillCreature);

            // TODO: Handle Achievements
        }

        /// <summary>
        /// Calculate experience rewarded to <paramref name="player"/> for killing this <see cref="IUnitEntity"/>.
        /// </summary>
        /// <remarks>
        /// No authentic "kill experience" game table has been mapped yet, this approximates using the quest
        /// per-level base experience value scaled down, plus a level differential penalty for killing creatures
        /// well below the player's level. Should be replaced/tuned once authentic client values are sourced.
        /// </remarks>
        private uint CalculateKillXp(IPlayer player)
        {
            XpPerLevelEntry xpEntry = GameTableManager.Instance.XpPerLevel.GetEntry(Level);
            if (xpEntry == null)
                return 0u;

            float xp = xpEntry.BaseQuestXpPerLevel * KillXpBaseMultiplier;
            xp *= GetLevelDifferentialMultiplier((int)player.Level - (int)Level);

            return (uint)xp;
        }

        private const float KillXpBaseMultiplier = 0.15f;

        /// <summary>
        /// Returns a multiplier applied to kill experience based on how far below the killer's level this
        /// <see cref="IUnitEntity"/> is, to discourage farming heavily under-levelled creatures.
        /// </summary>
        private static float GetLevelDifferentialMultiplier(int killerLevelAboveTarget)
        {
            return killerLevelAboveTarget switch
            {
                <= 5  => 1f,
                <= 10 => 0.5f,
                <= 15 => 0.25f,
                _     => 0f
            };
        }

        /// <summary>
        /// Set target to supplied target guid.
        /// </summary>
        /// <remarks>
        /// A null target will clear the current target.
        /// </remarks>
        public void SetTarget(uint? target, uint threat = 0u)
        {
            SetTarget(target != null ? GetVisible<IWorldEntity>(target.Value) : null, threat);
        }

        /// <summary>
        /// Set target to supplied <see cref="IUnitEntity"/>.
        /// </summary>
        /// <remarks>
        /// A null target will clear the current target.
        /// </remarks>
        public virtual void SetTarget(IWorldEntity target, uint threat = 0u)
        {
            // notify current target they are no longer the target
            if (TargetGuid != null)
                GetVisible<IWorldEntity>(TargetGuid.Value)?.OnUntargeted(this);

            target?.OnTargeted(this);

            EnqueueToVisible(new ServerEntityTargetUnit
            {
                UnitId      = Guid,
                NewTargetId = target?.Guid ?? 0u,
                ThreatLevel = threat
            });

            TargetGuid = target?.Guid;
        }

        /// <summary>
        /// Invoked when a new <see cref="IHostileEntity"/> is added to the threat list.
        /// </summary>
        public virtual void OnThreatAddTarget(IHostileEntity hostile)
        {
            UpdateCombatState();
            scriptCollection?.Invoke<IUnitScript>(s => s.OnThreatAddTarget(hostile));
        }

        /// <summary>
        /// Invoked when an existing <see cref="IHostileEntity"/> is removed from the threat list.
        /// </summary>
        public virtual void OnThreatRemoveTarget(IHostileEntity hostile)
        {
            UpdateCombatState();
            scriptCollection?.Invoke<IUnitScript>(s => s.OnThreatRemoveTarget(hostile));
        }

        /// <summary>
        /// Invoked when an existing <see cref="IHostileEntity"/> is update on the threat list.
        /// </summary>
        public virtual void OnThreatChange(IHostileEntity hostile)
        {
            scriptCollection?.Invoke<IUnitScript>(s => s.OnThreatChange(hostile));
        }

        private void UpdateCombatState()
        {
            // ensure conditions for combat state change are met
            if (ThreatManager.IsThreatened == InCombat)
                return;

            bool previousCombatState = InCombat;
            InCombat = ThreatManager.IsThreatened;

            if (!previousCombatState && InCombat)
                scriptCollection?.Invoke<IUnitScript>(s => s.OnEnterCombat());
            else if (previousCombatState && !InCombat)
                scriptCollection?.Invoke<IUnitScript>(s => s.OnLeaveCombat());

            Sheathed   = !InCombat;
            SetStandState(InCombat ? StandState.Stand : StandState.State0);

            statUpdateManager.OnCombatStateUpdate(InCombat);
        }

        /// <summary>
        /// Invoked when <see cref="IWorldEntity"/> has a <see cref="Stat"/> updated.
        /// </summary>
        protected override void OnStatUpdate(IStatValue statValue, float previousValue)
        {
            statUpdateManager.OnStatUpdate(statValue, previousValue);
        }
    }
}
