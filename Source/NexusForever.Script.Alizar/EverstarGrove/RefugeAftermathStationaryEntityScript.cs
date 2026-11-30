using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Attached by creature id to the settlers of the burning Elderoot Refuge that are NonPlayer creatures and must stay where they are: the weeping
    /// Everstar settlers (46056, 46057) and the dead alchemist assistants (46020, 51365). Like <see cref="StationaryFloraEntityScript"/> it intentionally does
    /// nothing beyond existing: a dedicated script is the only way to keep the generic combat AI off a creature, and these are Exile creatures (faction
    /// 171) that Dominion players would otherwise be attacked by, or be able to start a fight with.
    /// </summary>
    [ScriptFilterCreatureId(46056, 46057, 46020, 51365)]
    public class RefugeAftermathStationaryEntityScript : INonPlayerScript, IOwnedScript<ICreatureEntity>
    {
        public void OnLoad(ICreatureEntity owner)
        {
        }
    }
}
