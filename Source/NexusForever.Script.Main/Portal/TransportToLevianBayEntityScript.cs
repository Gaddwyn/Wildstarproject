using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Main.Portal
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the "Transport to Levian Bay" prop (creature 70173) placed
    /// in Crimson Isle. Destination is Levian Bay's own character-creation spawn point (World 1387) - see the
    /// remarks on <see cref="TransportToNorthernWildsEntityScript"/> for why.
    /// </summary>
    [ScriptFilterScriptName("TransportToLevianBayEntityScript")]
    public class TransportToLevianBayEntityScript : TeleportPortalEntityScript
    {
        protected override ushort DestinationWorldId => 1387;
        protected override float DestinationX => -3835.341f;
        protected override float DestinationY => -980.2174f;
        protected override float DestinationZ => -6050.524f;
    }
}
