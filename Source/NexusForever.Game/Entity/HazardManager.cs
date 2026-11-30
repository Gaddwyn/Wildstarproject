using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Hazard;
using NexusForever.Game.Spell;
using NexusForever.Game.Static.Hazard;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Hazard;
using NetworkHazard = NexusForever.Network.World.Message.Model.Hazard.Hazard;

namespace NexusForever.Game.Entity
{
    /// <summary>
    /// The environmental hazards of a player: a meter that fills while they are exposed to something (the "Radioactive Pool" of the Everstar Grove), that goes
    /// back down once they are not, and that makes the poison of the threshold that it reached run on them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The client has the whole system (the table Hazard, the meter that its interface shows and the messages ServerHazardList and ServerHazardAction), the
    /// server only had the messages. The hazard 190 "Radioactive Pool" is a radiation meter of 100 that rises by 2, with the thresholds 10, 50 and 90 whose
    /// poisons are the spells "Radiation Poison T1, T2 and T3 - Hazard - Everstar Grove" (50276, 50298, 50299, 2% of the maximum health every second).
    /// </para>
    /// <para>
    /// TODO: not compared to retail: the meter rises by <see cref="HazardEntry.MeterChangeRate"/> per second while exposed and goes down by the same amount
    /// otherwise (the table does not say how fast, nor what its flags mean), the fields CurrentThreshold (the number of thresholds that were reached) and
    /// PulseTimeLeft of the hazard that is sent to the client are guesses, and where the pools are (<see cref="RadioactivePoolMap"/>) comes from the terrain.
    /// </para>
    /// </remarks>
    public class HazardManager : IHazardManager
    {
        private const uint RadioactivePoolHazardId = 190u;

        // the Eastern continent
        private const uint EasternWorldId = 990u;

        private static readonly TimeSpan SendInterval   = TimeSpan.FromSeconds(1d);
        private static readonly TimeSpan PoisonInterval = TimeSpan.FromSeconds(1d);

        private sealed class HazardState
        {
            public HazardEntry Entry { get; init; }
            public float Meter { get; set; }

            // number of thresholds that the meter has reached
            public int Tier { get; set; }

            public double SinceSent { get; set; }

            // time since the poison last hurt
            public double SincePoison { get; set; }
        }

        private readonly IPlayer owner;
        private readonly Dictionary<uint, HazardState> hazards = [];

        public HazardManager(IPlayer owner)
        {
            this.owner = owner;
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            if (owner.IsLoading)
                return;

            bool exposed = owner.IsAlive
                && owner.Map?.Entry?.Id == EasternWorldId
                && RadioactivePoolMap.IsInPool(owner.Position.X, owner.Position.Z);

            // the common case: nothing to do far from the pools
            if (!exposed && hazards.Count == 0)
                return;

            if (!owner.IsAlive)
            {
                Clear();
                return;
            }

            Tick(RadioactivePoolHazardId, exposed, lastTick);
        }

        private void Tick(uint hazardId, bool exposed, double lastTick)
        {
            if (!hazards.TryGetValue(hazardId, out HazardState state))
            {
                if (!exposed)
                    return;

                HazardEntry entry = GameTableManager.Instance.Hazard?.GetEntry(hazardId);
                if (entry == null)
                    return;

                state = new HazardState { Entry = entry };
                hazards.Add(hazardId, state);

                SendList();
                SendAction(hazardId, HazardAction.Enable);
            }

            float step = state.Entry.MeterChangeRate * (float)lastTick;
            float meter = Math.Clamp(state.Meter + (exposed ? step : -step), 0f, state.Entry.MeterMaxValue);
            bool changed = meter != state.Meter;
            state.Meter = meter;

            int tier = GetTier(state);
            if (tier != state.Tier)
            {
                ChangePoison(state, tier);
                state.Tier = tier;
                changed = true;
            }

            if (!exposed && state.Meter <= 0f)
            {
                Remove(hazardId);
                return;
            }

            Poison(state, lastTick);

            state.SinceSent += lastTick;
            if (changed && state.SinceSent >= SendInterval.TotalSeconds)
            {
                state.SinceSent = 0d;
                SendList();
                SendAction(hazardId, HazardAction.TriggerHazardsUpdatedEvent);
            }
        }

        /// <summary>
        /// Hurt the player once a second with the poison of the threshold of the meter.
        /// </summary>
        /// <remarks>
        /// The poison spells have a Damage effect (a magic tick of 2%, 5% and 15% of the maximum health every second), but it never lands: the damage of a
        /// spell is not applied to the unit that cast it, and the poison is cast by the player on themselves. The ticks are done here, with the values of the
        /// effect, and the spell stays for the status that the player sees.
        /// </remarks>
        private void Poison(HazardState state, double lastTick)
        {
            uint poison = GetPoisonSpell(state, state.Tier);
            if (poison == 0u)
            {
                state.SincePoison = 0d;
                return;
            }

            state.SincePoison += lastTick;
            if (state.SincePoison < PoisonInterval.TotalSeconds)
                return;

            state.SincePoison -= PoisonInterval.TotalSeconds;

            Spell4EffectsEntry effect = GameTableManager.Instance.Spell4Effects.Entries
                .FirstOrDefault(e => e.SpellId == poison && e.EffectType == SpellEffectType.Damage);
            if (effect == null || effect.ParameterType[0] != SpellEffectParameterType.TargetMaxHealth)
                return;

            uint damage = (uint)MathF.Round(owner.MaxHealth * effect.ParameterValue[0]);
            if (damage > 0u)
                owner.ModifyHealth(damage, effect.DamageType, null);
        }

        /// <summary>
        /// Return the number of thresholds of the hazard that its meter has reached.
        /// </summary>
        private static int GetTier(HazardState state)
        {
            float[] thresholds = [state.Entry.MeterThreshold00, state.Entry.MeterThreshold01, state.Entry.MeterThreshold02];
            uint[] procs       = [state.Entry.Spell4IdThresholdProc00, state.Entry.Spell4IdThresholdProc01, state.Entry.Spell4IdThresholdProc02];

            int tier = 0;
            for (int i = 0; i < thresholds.Length; i++)
                if (procs[i] != 0u && state.Meter >= thresholds[i])
                    tier = i + 1;

            return tier;
        }

        private static uint GetPoisonSpell(HazardState state, int tier)
        {
            return tier switch
            {
                1 => state.Entry.Spell4IdThresholdProc00,
                2 => state.Entry.Spell4IdThresholdProc01,
                3 => state.Entry.Spell4IdThresholdProc02,
                _ => 0u
            };
        }

        /// <summary>
        /// End the poison of the threshold that the meter was at and start the one of the threshold that it is at now.
        /// </summary>
        private void ChangePoison(HazardState state, int tier)
        {
            uint previous = GetPoisonSpell(state, state.Tier);
            if (previous != 0u)
                owner.GetSpellBySpellId(previous)?.Finish();

            uint poison = GetPoisonSpell(state, tier);
            if (poison == 0u)
                return;

            // not a cast of the player: the poison is applied to its target, which is them, and goes on until it is ended
            owner.CastSpell(poison, new SpellParameters
            {
                PrimaryTargetId        = owner.Guid,
                UserInitiatedSpellCast = false
            });
        }

        private void Remove(uint hazardId)
        {
            if (!hazards.Remove(hazardId, out HazardState state))
                return;

            uint poison = GetPoisonSpell(state, state.Tier);
            if (poison != 0u)
                owner.GetSpellBySpellId(poison)?.Finish();

            SendAction(hazardId, HazardAction.Remove);
            SendList();
        }

        /// <summary>
        /// Remove every hazard of the player, and what they did to them.
        /// </summary>
        public void Clear()
        {
            foreach (uint hazardId in hazards.Keys.ToList())
                Remove(hazardId);
        }

        private void SendList()
        {
            owner.Session.EnqueueMessageEncrypted(new ServerHazardList
            {
                Hazards = hazards.Values.Select(BuildHazard).ToList()
            });
        }

        private void SendAction(uint hazardId, HazardAction action)
        {
            owner.Session.EnqueueMessageEncrypted(new ServerHazardAction
            {
                HazardId = hazardId,
                Action   = action
            });
        }

        private static NetworkHazard BuildHazard(HazardState state)
        {
            return new NetworkHazard
            {
                HazardId         = (ushort)state.Entry.Id,
                Type             = (HazardType)state.Entry.HazardTypeEnum,
                MeterValue       = state.Meter,
                MaxValue         = state.Entry.MeterMaxValue,
                CurrentThreshold = (uint)state.Tier,
                ProcSpell4Id     = GetPoisonSpell(state, state.Tier),
                HazardUnitId     = 0u,
                PulseTimeLeft    = 0u,
                UnitBased        = false,
                StartsFull       = false,
                Enabled          = true,
                Suspended        = false,
                DoNotRefill      = false
            };
        }
    }
}
