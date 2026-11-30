using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Script.Template;
using NexusForever.Script.Template.AI;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;
using NexusForever.Shared.Game;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// The two Eldan Security Beams of Exo-Lab 71: The Arboretum (creature 36198, the visible green laser that patrols a spline, and
    /// 36197, an invisible emitter). They are hostile to players in the client data, so the generic combat AI made them aggro, chase
    /// and punch players from across the room; they are supposed to be hazards that only hurt whoever touches them.
    /// </summary>
    /// <remarks>
    /// <see cref="INoAggroScript"/> keeps <see cref="CombatAI"/> (generic fallback and the spline patrol) from ever picking a target, and
    /// this script applies the hazard damage itself. The damage spell is the real one, Spell4 83282 "Everstar Grove - Eldan Security
    /// Beam - Proxy - DJU" (a Damage effect with range 0-2, the Proxy of the persistent Spell4 83281), cast on every player within that
    /// range. TODO: the retail cadence and exact trigger of the hazard are not known - one hit per player every
    /// <see cref="DamageInterval"/> while inside the beam is an approximation, and the behaviour is untested against retail.
    /// </remarks>
    [ScriptFilterCreatureId(36197, 36198)]
    public class EldanSecurityBeamEntityScript : INonPlayerScript, INoAggroScript, IOwnedScript<ICreatureEntity>
    {
        private const uint BeamDamageSpell4Id = 83282;
        private const float HazardRange       = 2f;

        private static readonly TimeSpan DamageInterval = TimeSpan.FromSeconds(1.5d);

        public bool AggroDisabled => true;

        private readonly IFactory<ISpellParameters> spellParametersFactory;

        private readonly Dictionary<uint, IPlayer> playersInRange = [];
        private readonly UpdateTimer damageTimer = new(DamageInterval);

        private ICreatureEntity entity;

        public EldanSecurityBeamEntityScript(
            IFactory<ISpellParameters> spellParametersFactory)
        {
            this.spellParametersFactory = spellParametersFactory;
        }

        public void OnLoad(ICreatureEntity owner)
        {
            entity = owner;
            entity.SetInRangeCheck(HazardRange);
        }

        public void OnEnterRange(IGridEntity gridEntity)
        {
            if (gridEntity is IPlayer player)
                playersInRange[player.Guid] = player;
        }

        public void OnExitRange(IGridEntity gridEntity)
        {
            playersInRange.Remove(gridEntity.Guid);
        }

        public void Update(double lastTick)
        {
            damageTimer.Update(lastTick);
            if (!damageTimer.HasElapsed)
                return;

            damageTimer.Reset();

            if (!entity.IsAlive || playersInRange.Count == 0 || entity.IsCasting())
                return;

            foreach (IPlayer player in playersInRange.Values.ToList())
            {
                if (!player.IsAlive)
                    continue;

                ISpellParameters spellParameters = spellParametersFactory.Resolve();
                spellParameters.PrimaryTargetId = player.Guid;
                entity.CastSpell(BeamDamageSpell4Id, spellParameters);
            }
        }
    }
}
