using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Game.Abstract.Spell.Info.Patch;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Info.Patch
{
    /// <summary>
    /// "Avalanche - Camera Shake" (spell 26265, base spell 12762): the ground shakes for the players that are within 60 units of a running avalanche of the Northern Wilds.
    /// </summary>
    /// <remarks>
    /// Same patch as <see cref="AvalancheKnockdownSpellInfoPatch"/>: the effects go to the explicit target, the avalanche casts the spell on each player within its range.
    /// </remarks>
    [SpellInfoPatchSpellBaseId(12762)]
    public class AvalancheCameraShakeSpellInfoPatch : ISpellInfoPatch
    {
        public void Patch(ISpellInfo spellInfo)
        {
            foreach (Spell4EffectsEntry effect in spellInfo.Effects)
                if (effect.TargetFlags == SpellEffectTargetFlags.ImplicitTarget)
                    effect.TargetFlags = SpellEffectTargetFlags.ExplicitTarget;
        }
    }
}
