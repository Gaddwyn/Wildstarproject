using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Second-stage variant of <see cref="DirectionArrowEntityScript"/>, attached by name via `entity_script`.
    /// </summary>
    [ScriptFilterScriptName("DirectionArrowPt2EntityScript")]
    public class DirectionArrowPt2EntityScript : IOwnedScript<IWorldEntity>
    {
    }
}
