using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Attached by creature id to "Elderoot Tendril" (52367) and "Agitated Fungal Growth" (46387) placements in
    /// Everstar Grove/the Arboretum. Neither has an entity_script or entity_spline row in the world database
    /// seed data, so without this they fall back to DefaultCombatAIEntityScript's unconditional idle-wander -
    /// this codebase has no "stationary" concept at all (no Creature2/entity column encodes it), so the only
    /// way to opt a creature out of the generic fallback is to give it a dedicated script. Confirmed live these
    /// two should not move. Intentionally does nothing beyond existing.
    /// </summary>
    [ScriptFilterCreatureId(52367, 46387)]
    public class StationaryFloraEntityScript : INonPlayerScript, IOwnedScript<ICreatureEntity>
    {
        public void OnLoad(ICreatureEntity owner)
        {
        }
    }
}
