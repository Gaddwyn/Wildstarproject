using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Spell;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the "Sim-Turret" combat targets of "The Face of the Enemy"
    /// (creature 73494 Exile / 74862 Dominion, objective "Interrupt the creature using one of your
    /// abilities, then destroy it"). Confirmed via real client footage: the turret carries a visible energy
    /// shield (a grey bar over its health) labelled "Disruptive/Interrupt Armor" that must be broken before
    /// it can take damage.
    /// </summary>
    /// <remarks>
    /// Grounded in the engine's existing (already-implemented) Interrupt Armor system rather than any custom
    /// state: <see cref="IUnitEntity.InterruptArmor"/> defaults to 1 for every unit
    /// (<see cref="IWorldEntity.InterruptArmor"/>), and <see cref="IUnitEntity.ApplyCCState"/> already blocks
    /// any "hard" crowd control (Stun, Sleep, Knockdown, etc. - see UnitEntity.HardCrowdControlStates) and
    /// consumes one Interrupt Armor charge instead of applying it, as long as a charge remains. Confirmed via
    /// the Engineer's basic "Zap" ability (Spell4 25635 family), which applies CCState.Stun - the exact real
    /// interrupt mechanic this quest is teaching. Once Interrupt Armor reaches 0, the shield is permanently
    /// broken (matches "interrupt it, THEN destroy it" - a one-time break, not a recurring window).
    /// </remarks>
    [ScriptFilterScriptName("ShieldedTrainingTargetEntityScript")]
    public class ShieldedTrainingTargetEntityScript : IUnitScript, IOwnedScript<ICreatureEntity>
    {
        private ICreatureEntity entity;
        private bool shieldBroken;

        public void OnLoad(ICreatureEntity owner)
        {
            entity = owner;
        }

        public void Update(double lastTick)
        {
            if (!shieldBroken && entity.InterruptArmour <= 0f)
                shieldBroken = true;
        }

        public void OnHealthChange(IUnitEntity source, uint amount, DamageType? type)
        {
            if (shieldBroken)
                return;

            if (type is DamageType.Heal or null)
                return;

            if (!entity.IsAlive)
                return;

            // shield still up - negate the damage that was just applied
            entity.ModifyHealth(amount, DamageType.Heal, null);
        }
    }
}
