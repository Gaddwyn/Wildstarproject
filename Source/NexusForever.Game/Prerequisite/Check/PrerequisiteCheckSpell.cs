using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.UnderSpell)]
    public class PrerequisiteCheckSpell : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckSpell> log;

        public PrerequisiteCheckSpell(
            ILogger<PrerequisiteCheckSpell> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            if (value == 0 && objectId == 0)
                return false;

            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return player.HasSpell(s => s.Spell4Id == value, out ISpell equalSpell);
                case PrerequisiteComparison.NotEqual:
                    return !player.HasSpell(s => s.Spell4Id == value && !IsApplyingFirstEffect(s, player, parameters), out ISpell notEqualSpell);
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.UnderSpell}!");
                    return false;
            }
        }

        /// <summary>
        /// Returns whether the supplied spell is the one that is applying the effect the prerequisite is the condition of, and has not applied anything to
        /// the player yet: it is then only being cast by them, they are not under it.
        /// </summary>
        /// <remarks>
        /// Effects such as the Path experience of "Uncovering Discovery" are only applied "if not under the spell", with the spell itself: the effect that
        /// follows the first one of the cast (a fluff effect that stays on the caster for 30 seconds) is what makes a second discovery within that time
        /// give nothing. The spell that was applying the effect used to count as well, so the first discovery gave nothing either.
        /// TODO: not compared to retail, the comparison <see cref="PrerequisiteComparison.Equal"/> is left as it was.
        /// </remarks>
        private static bool IsApplyingFirstEffect(ISpell spell, IPlayer player, IPrerequisiteParameters parameters)
        {
            return ReferenceEquals(spell, parameters?.Spell) && spell.GetTarget(player) == null;
        }
    }
}
