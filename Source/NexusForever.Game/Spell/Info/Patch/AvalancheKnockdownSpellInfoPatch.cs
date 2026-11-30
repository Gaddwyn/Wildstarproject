using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Game.Abstract.Spell.Info.Patch;
using NexusForever.Game.Static.Spell;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Spell.Info.Patch
{
    /// <summary>
    /// "Knockdown - Avalanche Proxy" (spell 26298, base spell 12795): what a running avalanche of the Northern Wilds does to the players that it runs over: knockdown for 2.5 seconds, damage,
    /// and the progress of the achievement "Snow Smash" (3504).
    /// </summary>
    /// <remarks>
    /// Same patch as <see cref="DawngrazerStampedeKnockdownSpellInfoPatch"/>: the effects are moved from the implicit targets to the explicit target, the avalanche (<c>AvalancheEntityScript</c>) finds the players
    /// that it hits and casts the spell on each of them, with a delay between two knockdowns (the client data stops a second one by the spell 26327, a proxy that the engine does not run the
    /// same way). The rows of the effects belong to this spell alone.
    /// </remarks>
    [SpellInfoPatchSpellBaseId(12795)]
    public class AvalancheKnockdownSpellInfoPatch : ISpellInfoPatch
    {
        public void Patch(ISpellInfo spellInfo)
        {
            foreach (Spell4EffectsEntry effect in spellInfo.Effects)
                if (effect.TargetFlags == SpellEffectTargetFlags.ImplicitTarget)
                    effect.TargetFlags = SpellEffectTargetFlags.ExplicitTarget;
        }
    }
}
