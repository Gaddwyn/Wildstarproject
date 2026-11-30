using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Main.Portal
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the "Transport to Everstar Grove" prop (creature 70172,
    /// InstancePortalId 219) placed in Northern Wilds. Destination is Everstar Grove's own character-creation
    /// spawn point (World 990, see the character_create seed data) - see the remarks on
    /// <see cref="TransportToNorthernWildsEntityScript"/> for why.
    /// </summary>
    [ScriptFilterScriptName("TransportToEverstarGroveEntityScript")]
    public class TransportToEverstarGroveEntityScript : TeleportPortalEntityScript
    {
        protected override ushort DestinationWorldId => 990;
        protected override float DestinationX => -771.823f;
        protected override float DestinationY => -904.2852f;
        protected override float DestinationZ => -2269.56f;
    }
}
