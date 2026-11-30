using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via the `entity_script` table) to the direction arrow props used to guide players
    /// through the New Player Experience tutorial.
    /// </summary>
    /// <remarks>
    /// TODO: purely a marker for now - the arrow's pointing direction is baked into its spawn rotation and
    /// no other server-side behaviour has been identified. Exists so the entity has a resolvable script
    /// rather than failing to load.
    /// </remarks>
    [ScriptFilterScriptName("DirectionArrowEntityScript")]
    public class DirectionArrowEntityScript : IOwnedScript<IWorldEntity>
    {
    }
}
