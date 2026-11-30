using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Attached by creature id to "Bramble Trap" (27768) placements - quest 6296 "Nature's Uprising" objective 1
    /// ("rescue the Exiles"). Quest progress already completes correctly with no script at all: the generic
    /// ClientActivateUnitCastHandler pipeline fires ActivateEntity/ActivateTargetGroup/SucceedCSI regardless of
    /// whether a script is attached. The gap is purely visual - nothing anywhere casts the trap's own activation
    /// spell (Creature2Entry.Spell4IdActivate00 = 56669, ActivateText "Destroying", 2000ms cast time, confirmed
    /// against the client GameTable), so the trap never played its "opening" animation when rescued. Confirmed
    /// live the animation is missing.
    /// </summary>
    [ScriptFilterCreatureId(27768)]
    public class BrambleTrapEntityScript : INonPlayerScript, IOwnedScript<ICreatureEntity>
    {
        private const uint DestroyingSpell4Id = 56669;

        private ICreatureEntity entity;

        #region Dependency Injection

        private readonly IFactory<ISpellParameters> spellParametersFactory;

        public BrambleTrapEntityScript(
            IFactory<ISpellParameters> spellParametersFactory)
        {
            this.spellParametersFactory = spellParametersFactory;
        }

        #endregion

        public void OnLoad(ICreatureEntity owner)
        {
            entity = owner;
        }

        public void OnActivateCast(IPlayer activator)
        {
            entity.CastSpell(DestroyingSpell4Id, spellParametersFactory.Resolve());
        }
    }
}
