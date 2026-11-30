using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Game.Abstract.Spell.Info.Patch;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Info.Patch
{
    /// <summary>
    /// "Dawngrazer Stampede - Knockdown - Everstar Grove" (spell 33659, base spell 19643), what a running Mysthoof Dawngrazer does to the player it runs over: knockdown for
    /// 1.5 seconds and the Ravel signal of the achievement "Hoofing It" (3500).
    /// </summary>
    /// <remarks>
    /// The effects of the spell hit the "implicit targets", the units that the area of the spell finds around the caster. The area of this spell has no range in the client data
    /// (the target range of the spell is 0, the constraint only keeps units that are less than 0.1 away), so with the targeting of the server the knockdown never finds anybody.
    /// The effects are moved to the explicit target instead, the one that the caster picked: the stampede (<c>DawngrazerStampedeMapScript</c>) finds the players that are run over
    /// and casts the spell on each of them. The rows of the effects belong to this spell alone.
    /// </remarks>
    [SpellInfoPatchSpellBaseId(19643)]
    public class DawngrazerStampedeKnockdownSpellInfoPatch : ISpellInfoPatch
    {
        public void Patch(ISpellInfo spellInfo)
        {
            foreach (Spell4EffectsEntry effect in spellInfo.Effects)
                if (effect.TargetFlags == SpellEffectTargetFlags.ImplicitTarget)
                    effect.TargetFlags = SpellEffectTargetFlags.ExplicitTarget;
        }
    }
}
