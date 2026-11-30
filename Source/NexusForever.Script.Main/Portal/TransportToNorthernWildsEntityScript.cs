using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Main.Portal
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the "Transport to Northern Wilds" prop (creature 70663,
    /// InstancePortalId 234) placed in Everstar Grove. Destination is Northern Wilds' own character-creation
    /// spawn point (World 426, see the character_create seed data) - the real in-zone arrival point for this
    /// portal wasn't available, but landing at the zone's own designated entry point is a reasonable,
    /// non-fabricated destination rather than an arbitrary guess.
    /// </summary>
    [ScriptFilterScriptName("TransportToNorthernWildsEntityScript")]
    public class TransportToNorthernWildsEntityScript : TeleportPortalEntityScript
    {
        protected override ushort DestinationWorldId => 426;
        protected override float DestinationX => 4110.71f;
        protected override float DestinationY => -658.6249f;
        protected override float DestinationZ => -5145.48f;
    }
}
