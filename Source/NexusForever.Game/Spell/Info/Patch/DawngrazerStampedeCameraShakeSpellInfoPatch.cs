using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Game.Abstract.Spell.Info.Patch;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Info.Patch
{
    /// <summary>
    /// "Dawngrazer Stampede - Camera Shake - Everstar Grove" (spell 34052, base spell 20026): the ground shakes for the players that are within 50 units of a running herd.
    /// </summary>
    /// <remarks>
    /// Same patch as <see cref="DawngrazerStampedeKnockdownSpellInfoPatch"/>: its effect (a "fluff" cue for the client) is moved from the implicit targets to the explicit
    /// target, the stampede casts the spell on each player within the range of the constraint of the spell (50 units).
    /// </remarks>
    [SpellInfoPatchSpellBaseId(20026)]
    public class DawngrazerStampedeCameraShakeSpellInfoPatch : ISpellInfoPatch
    {
        public void Patch(ISpellInfo spellInfo)
        {
            foreach (Spell4EffectsEntry effect in spellInfo.Effects)
                if (effect.TargetFlags == SpellEffectTargetFlags.ImplicitTarget)
                    effect.TargetFlags = SpellEffectTargetFlags.ExplicitTarget;
        }
    }
}
