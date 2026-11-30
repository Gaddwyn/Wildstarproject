using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the "Extra Booster" props (creature 73461) along the
    /// hoverboard race course. Applies a temporary mount speed boost to any player riding over one.
    /// </summary>
    /// <remarks>
    /// The real client spell for this prop is "Sprint" (Spell4 40364, a MountSpeedMultiplier property
    /// modifier, confirmed via SpellWorks with a duration of ~2 seconds), but the underlying
    /// property-modifier system has no duration/expiry handling yet (see the "TODO: Handle removing spell
    /// modifiers" note in SpellEffectHandler.HandleEffectPropertyModifier) - casting it directly would leave
    /// the player permanently boosted. To avoid depending on that unfinished system, this script casts the
    /// spell then removes the modifier itself after the same duration.
    /// </remarks>
    [ScriptFilterScriptName("SpeedBoostEntityScript")]
    public class SpeedBoostEntityScript : IGridEntityScript, IOwnedScript<IWorldEntity>
    {
        private const uint SpeedBoostSpellId = 40364;
        private const double BoostDurationSeconds = 2d;
        private const float RangeCheckDistance = 3f;

        private readonly IFactory<ISpellParameters> spellParametersFactory;
        private readonly Dictionary<IPlayer, double> activeBoosts = new();

        public SpeedBoostEntityScript(IFactory<ISpellParameters> spellParametersFactory)
        {
            this.spellParametersFactory = spellParametersFactory;
        }

        public void OnLoad(IWorldEntity owner)
        {
            owner.SetInRangeCheck(RangeCheckDistance);
        }

        public void OnEnterRange(IGridEntity entity)
        {
            if (entity is not IPlayer player)
                return;

            if (!activeBoosts.ContainsKey(player))
                player.CastSpell(SpeedBoostSpellId, spellParametersFactory.Resolve());

            activeBoosts[player] = BoostDurationSeconds;
        }

        public void Update(double lastTick)
        {
            if (activeBoosts.Count == 0)
                return;

            List<IPlayer> expired = null;
            foreach (IPlayer player in activeBoosts.Keys)
            {
                double remaining = activeBoosts[player] - lastTick;
                if (remaining <= 0d)
                {
                    player.RemoveSpellProperty(Property.MountSpeedMultiplier, SpeedBoostSpellId);
                    (expired ??= new List<IPlayer>()).Add(player);
                }
                else
                    activeBoosts[player] = remaining;
            }

            if (expired != null)
                foreach (IPlayer player in expired)
                    activeBoosts.Remove(player);
        }
    }
}
