using System.Collections.Immutable;
using System.Numerics;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Combat;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Movement.Command.Position;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Combat.CrowdControl;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.Game.Static.Reputation;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Script.Template.Event;
using NexusForever.Shared.Game;
using NexusForever.Shared;

namespace NexusForever.Script.Template.AI
{
    public class CombatAI : IUnitScript, IOwnedScript<ICreatureEntity>
    {
        protected ICreatureEntity entity;

        private int autoAttackIndex = 0;
        /// <summary>
        /// Creature2ArcheTypeId of props and hazards, which never chase.
        /// </summary>
        private const uint StationaryArcheTypeId = 29u;

        /// <summary>
        /// Distance in front of the creature at which it notices a player and attacks.
        /// </summary>
        /// <remarks>
        /// TODO: the aggro, rear aggro and leash distances are estimates, the client data has no aggro or leash radius for creatures.
        /// The previous fixed 15 units noticed players from far away and from behind.
        /// </remarks>
        protected virtual float AggroRange => 8f;

        /// <summary>
        /// Distance at which the creature notices a player that is behind it (outside of <see cref="FrontArc"/>).
        /// </summary>
        protected virtual float RearAggroRange => 3f;

        /// <summary>
        /// How far from its spawn point the creature follows a target before giving up, healing and walking back.
        /// </summary>
        protected virtual float LeashDistance => 35f;

        /// <summary>
        /// Half of the angle in front of the creature in which it sees players at <see cref="AggroRange"/>, in radians (120 degrees).
        /// </summary>
        private const float FrontArc = MathF.PI * 2f / 3f;

        /// <summary>
        /// Number of levels that a unit must be over a creature for the creature not to notice it at all (see <see cref="GetLevelAggroFactor"/>).
        /// </summary>
        private const int NoAggroLevelDifference = 10;

        private readonly Dictionary<uint, IGridEntity> aggroCandidates = [];
        private readonly UpdateTimer aggroScanTimer = new(TimeSpan.FromSeconds(0.5d));

        protected List<uint> autoAttacks = [5649, 5652];
        private readonly UpdateTimer autoAttackTimer = new(TimeSpan.FromSeconds(1.5d));

        private float chaseDistance = 5f;
        private readonly UpdateTimer chaseDistanceTimer = new(TimeSpan.FromSeconds(1f));

        private EntityWanderer wanderer;

        #region Dependency Injection

        private readonly IFactory<ISpellParameters> spellParametersFactory;
        private readonly IGameTableManager gameTableManager;
        private readonly IScriptEventFactory eventFactory;
        private readonly IScriptEventManager eventManager;
        private readonly IAssetManager assetManager;

        public CombatAI(
            IFactory<ISpellParameters> spellParametersFactory,
            IGameTableManager gameTableManager,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager,
            IAssetManager assetManager)
        {
            this.spellParametersFactory = spellParametersFactory;
            this.gameTableManager = gameTableManager;
            this.eventFactory = eventFactory;
            this.eventManager = eventManager;
            this.assetManager = assetManager;
        }

        #endregion

        /// <summary>
        /// Whether this creature is allowed to idle-wander outside combat. False by default so hand-authored
        /// named/boss scripts (which extend this class directly for their combat behaviour) keep their
        /// deliberate positioning - overridden to true by the generic fallback used by ordinary wildlife with
        /// no dedicated script.
        /// </summary>
        protected virtual bool CanWander => false;

        /// <summary>
        /// Invoked when <see cref="IScript"/> is loaded.
        /// </summary>
        public virtual void OnLoad(ICreatureEntity owner)
        {
            entity = owner;
            entity.SetInRangeCheck(AggroRange);

            if (CanWander)
                wanderer = new EntityWanderer(entity, eventFactory, eventManager);

            // real per-creature spell kit (from the Jabbithole reference import) if we have one, instead of
            // every creature in the game sharing the same 2 hardcoded placeholder spells. Round-robins through
            // whatever the creature actually knows the same way the placeholder list already did - it doesn't
            // distinguish attack/buff/heal roles, but real spells beat two generic ones for every monster
            ImmutableList<uint> knownSpells = assetManager.GetCreatureSpells(entity.CreatureId);
            if (!knownSpells.IsEmpty)
            {
                List<uint> usable = knownSpells.Where(id => gameTableManager.Spell4.GetEntry(id) != null).ToList();
                if (usable.Count > 0)
                    autoAttacks = usable;
            }
        }

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is added to <see cref="IBaseMap"/>.
        /// </summary>
        public virtual void OnAddToMap(IBaseMap map)
        {
            wanderer?.ScheduleNext();
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public virtual void Update(double lastTick)
        {
            eventManager.Update(lastTick);

            if (!entity.IsAlive)
                return;

            if (!entity.TargetGuid.HasValue)
            {
                ScanForTargets(lastTick);
                return;
            }

            // a hazard that handles damage itself (see INoAggroScript) must not chase or attack either: dealing damage puts both
            // units on each other's threat list, which sets a target even though AggroEntity refused to start combat
            if (entity.InvokeScriptCollection<bool, INoAggroScript>(s => s.AggroDisabled) == true)
                return;

            // too far from home: give up, the empty threat list makes SelectTarget heal the creature and send it back to its spawn point
            if (Vector3.Distance(entity.Position, entity.LeashPosition) > LeashDistance)
            {
                entity.ThreatManager.ClearThreatList();
                return;
            }

            if (entity.IsCasting())
                return;

            // Stun is the only CC state confirmed live to need this - the rest of HardCrowdControlStates
            // (Sleep/Polymorph/Fear/Hold/Knockdown/Disorient/Blind/Subdue) may belong here too, but that's
            // unconfirmed against authentic behaviour, so deliberately not assumed.
            if (entity.HasCCState(CCState.Stun))
                return;

            UpdateAI(lastTick);
        }

        protected virtual void UpdateAI(double lastTick)
        {
            autoAttackTimer.Update(lastTick);
            if (autoAttackTimer.HasElapsed)
            {
                DoAutoAttack();
                autoAttackTimer.Reset();
            }

            chaseDistanceTimer.Update(lastTick);
            if (chaseDistanceTimer.HasElapsed)
            {
                DoChase();
                chaseDistanceTimer.Reset();
            }
        }

        private void DoAutoAttack()
        {
            if (autoAttacks.Count == 0)
                return;

            if (!entity.TargetGuid.HasValue)
                return;

            IUnitEntity target = entity.Map.GetEntity<IUnitEntity>(entity.TargetGuid.Value);
            if (target == null)
                return;

            uint spell4Id = autoAttacks[autoAttackIndex];
            autoAttackIndex = (autoAttackIndex + 1) % autoAttacks.Count;

            Spell4Entry spell4Entry = gameTableManager.Spell4.GetEntry(spell4Id);
            if (spell4Entry == null)
                return;

            chaseDistance = Math.Min(chaseDistance, spell4Entry.TargetMaxRange);

            if (Vector3.Distance(entity.Position, target.Position) > spell4Entry.TargetMaxRange)
                return;

            ISpellParameters spellParameters = spellParametersFactory.Resolve();
            spellParameters.PrimaryTargetId = entity.TargetGuid.Value;
            entity.CastSpell(spell4Id, spellParameters);
        }

        private void DoChase()
        {
            if (!entity.TargetGuid.HasValue)
                return;

            // scenery (Thrasher Ferns, Poison Gas Clouds, Barkblight Eggs, ...) is archetype 29 in the client data: it can hurt what comes
            // within reach but never walks after anyone
            if (entity.CreatureInfo?.Entry.Creature2ArcheTypeId == StationaryArcheTypeId)
                return;

            IUnitEntity target = entity.Map.GetEntity<IUnitEntity>(entity.TargetGuid.Value);
            if (target == null)
                return;

            if (Vector3.Distance(entity.Position, target.Position) < chaseDistance)
                return;

            entity.MovementManager.Chase(target, chaseDistance / 2);
        }

        /// <summary>
        /// Invoked when <see cref="IPositionCommand"/> is finalised.
        /// </summary>
        public void OnPositionEntityCommandFinalise(IPositionCommand command)
        {
            if (!entity.TargetGuid.HasValue)
            {
                wanderer?.ScheduleNext();
                return;
            }

            entity.MovementManager.SetRotationFaceUnit(entity.TargetGuid.Value);
        }

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is added to range check range.
        /// </summary>
        public void OnEnterRange(IGridEntity entity)
        {
            // only players wake a creature up by walking close, creatures of hostile factions used to start fights with each other
            if (entity is not IPlayer)
                return;

            aggroCandidates[entity.Guid] = entity;
            TryAggro(entity);
        }

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is removed from range check range.
        /// </summary>
        public void OnExitRange(IGridEntity entity)
        {
            aggroCandidates.Remove(entity.Guid);
        }

        /// <summary>
        /// Re-checks the players that are inside the range check: aggro depends on the distance and on which side of the creature a
        /// player is, so a player that entered the range behind the creature must be noticed when getting close enough.
        /// </summary>
        private void ScanForTargets(double lastTick)
        {
            if (aggroCandidates.Count == 0)
                return;

            aggroScanTimer.Update(lastTick);
            if (!aggroScanTimer.HasElapsed)
                return;

            aggroScanTimer.Reset();

            foreach (IGridEntity candidate in aggroCandidates.Values.ToList())
            {
                TryAggro(candidate);
                if (entity.TargetGuid.HasValue)
                    return;
            }
        }

        private void TryAggro(IGridEntity candidate)
        {
            if (candidate is not IUnitEntity unit || !unit.IsAlive)
                return;

            float distance = Vector3.Distance(entity.Position, unit.Position);
            float range    = (IsBehind(unit) ? RearAggroRange : AggroRange) * GetLevelAggroFactor(unit);
            if (range <= 0f || distance > range)
                return;

            AggroEntity(candidate);
        }

        /// <summary>
        /// Return the part of the aggro range that a unit of its level makes a creature use.
        /// </summary>
        /// <remarks>
        /// The retail rule (described by the user): a unit of the level of the creature or under it is noticed from the whole range, the range of a unit that is over the creature goes down
        /// by a tenth of it for each level of difference, and from <see cref="NoAggroLevelDifference"/> levels over it (grey creatures) it is nothing: the creature only fights it if it
        /// is hurt first (<see cref="OnHealthChange"/> does not use the range). Only the aggro on sight is concerned.
        /// </remarks>
        private float GetLevelAggroFactor(IUnitEntity unit)
        {
            int difference = (int)unit.Level - (int)entity.Level;
            if (difference <= 0)
                return 1f;

            return MathF.Max(0f, 1f - difference / (float)NoAggroLevelDifference);
        }

        /// <summary>
        /// Returns whether the supplied unit is behind the creature (outside of its front arc).
        /// </summary>
        private bool IsBehind(IUnitEntity unit)
        {
            // same convention as the forced movement "forward" direction: yaw is the X rotation, offset by a quarter turn
            float facing   = -entity.Rotation.X - MathF.PI / 2f;
            float toTarget = MathF.Atan2(unit.Position.Z - entity.Position.Z, unit.Position.X - entity.Position.X);

            float difference = MathF.Abs(toTarget - facing) % (MathF.PI * 2f);
            if (difference > MathF.PI)
                difference = MathF.PI * 2f - difference;

            return difference > FrontArc;
        }

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is removed from vision range.
        /// </summary>
        public void OnRemoveVisibleEntity(IGridEntity entity)
        {
            if (entity.Guid == this.entity.TargetGuid)
                SelectTarget();
        }

        /// <summary>
        /// Invoked when health is changed by source <see cref="IUnitEntity"/>.
        /// </summary>
        public virtual void OnHealthChange(IUnitEntity source, uint amount, DamageType? type)
        {
            if (type is DamageType.Heal or null)
                return;

            AggroEntity(source);
        }

        /// <summary>
        /// Starts combat against <paramref name="source"/>.
        /// </summary>
        /// <param name="requireHostile">
        /// If true (the default, used for proximity aggro via <see cref="OnEnterRange"/>), this no-ops unless
        /// <paramref name="source"/>'s faction is Hostile. Pass false for damage-triggered retaliation on a
        /// creature that shouldn't proactively aggro on sight but should still fight back once attacked (real
        /// disposition data confirms Neutral wildlife still retaliates when struck first, unlike the current
        /// single Hostile-only gate this class applies to both cases) - subclasses opt into this explicitly per
        /// creature rather than changing the default for everything using this base class.
        /// </param>
        protected void AggroEntity(IGridEntity source, bool requireHostile = true)
        {
            if (!entity.IsAlive)
                return;

            if (entity.InCombat)
                return;

            // hazards that are hostile in the client data but must never fight (see INoAggroScript)
            if (entity.InvokeScriptCollection<bool, INoAggroScript>(s => s.AggroDisabled) == true)
                return;

            if (source is not IUnitEntity unit)
                return;

            // units without a faction (props placed with faction 0) can't be hostile, GetDispositionTo throws for faction 0
            if (requireHostile && (unit.Faction1 == 0 || entity.GetDispositionTo(unit.Faction1) != Disposition.Hostile))
                return;

            // stop any wandering in progress/pending - combat movement (chase/leash) takes over from here
            wanderer?.Cancel();

            var spellParameters = spellParametersFactory.Resolve();
            entity.CastSpell(41368, spellParameters);

            entity.MovementManager.Finalise();
            entity.MovementManager.SetRotationFaceUnit(unit.Guid);

            entity.ThreatManager.UpdateThreat(unit, 1);
        }

        /// <summary>
        /// Invoked when <see cref="IUnitEntity"/> enters combat.
        /// </summary>
        public virtual void OnEnterCombat()
        {
            // deliberately empty
        }

        /// <summary>
        /// Invoked when <see cref="IUnitEntity"/> leaves combat.
        /// </summary>
        public virtual void OnLeaveCombat()
        {
            // deliberately empty
        }

        /// <summary>
        /// Invoked when <see cref="IUnitEntity"/> is killed.
        /// </summary>
        public virtual void OnDeath()
        {
            // deliberately empty
        }

        /// <summary>
        /// Invoked when a new <see cref="IHostileEntity"/> is added to the threat list.
        /// </summary>
        public void OnThreatAddTarget(IHostileEntity hostile)
        {
            SelectTarget();
        }

        /// <summary>
        /// Invoked when an existing <see cref="IHostileEntity"/> is removed from the threat list.
        /// </summary>
        public void OnThreatRemoveTarget(IHostileEntity hostile)
        {
            SelectTarget();
        }

        /// <summary>
        /// Invoked when an existing <see cref="IHostileEntity"/> is update on the threat list.
        /// </summary>
        public void OnThreatChange(IHostileEntity hostile)
        {
            SelectTarget();
        }

        protected virtual void SelectTarget()
        {
            // ClearThreatList() (called from UnitEntity.OnDeath, before deathState is finalised to Dead) fires
            // OnThreatRemoveTarget for every entry, which lands here - without this guard, a kill triggers the
            // same "lost aggro" disengage as a live creature losing its target: Reset() heals the corpse back
            // to full HP and launches a leash-return spline, and the resulting relocation recomputes vision,
            // which can drop the killer out of range and derez the corpse (ServerEntityDestroy) before the
            // real respawn timer ever gets to run.
            if (!entity.IsAlive)
                return;

            IHostileEntity hostile = entity.ThreatManager.GetTopHostile();
            if (hostile == null)
            {
                Reset();
                return;
            }

            if (entity.TargetGuid == hostile.HatedUnitId)
                return;

            entity.SetTarget(hostile.HatedUnitId, hostile.Threat);
        }

        private void Reset()
        {
            entity.SetTarget((IWorldEntity)null);

            entity.ModifyHealth(entity.MaxHealth, DamageType.Heal, null);

            // TODO: cancel all pending spells

            // a zero-length spline (entity never left its leash position, eg. it was aggroed but never actually
            // chased far enough to move) still puts the entity into StateFlags.Move, which some clients render
            // as a stuck/bobbing movement animation despite no actual position change - skip it entirely
            if (Vector3.DistanceSquared(entity.Position, entity.LeashPosition) < 0.01f)
            {
                // no position command is launched in this branch, so OnPositionEntityCommandFinalise (which
                // normally reschedules wander once a leash-return spline finishes) never fires - without this,
                // any creature that ever fought near its own spawn point would never wander again afterwards
                wanderer?.ScheduleNext();
                return;
            }

            float speed = entity.GetPropertyValue(Property.MoveSpeedMultiplier) * 10f;
            entity.MovementManager.LaunchPathTo(entity.LeashPosition, speed);
        }
    }
}
