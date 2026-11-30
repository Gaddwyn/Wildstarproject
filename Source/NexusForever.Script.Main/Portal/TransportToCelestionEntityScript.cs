using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Main.Portal
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the "Portal to Celestion" prop (creature 32269) placed at Fort Firestorm in Everstar
    /// Grove, the portal quest 6844 "The Path to Celestion" sends the player through. Its activation spell (33983) is a bare Activate
    /// effect, like every other InstancePortal-style prop, so the destination has to be supplied here.
    /// </summary>
    /// <remarks>
    /// APPROXIMATE destination: the real arrival point of this portal isn't in the client data. The player lands 3 units east of
    /// Arwick Redleaf (creature 30682, Quest2 6844's receiver WorldLocation2 23560, world 51, zone 1569 "Glenview's Bulwark"), i.e. where
    /// the quest wants them to go next, on the open side of the hub. Unlike the other portals this isn't the destination zone's own
    /// character creation spawn point, because Celestion has none (the world 51 starting location is Thayd's).
    /// </remarks>
    [ScriptFilterScriptName("TransportToCelestionEntityScript")]
    public class TransportToCelestionEntityScript : TeleportPortalEntityScript
    {
        protected override ushort DestinationWorldId => 51;
        protected override float DestinationX => 1031.354f;
        protected override float DestinationY => -906.7152f;
        protected override float DestinationZ => -3052.675f;
    }
}
