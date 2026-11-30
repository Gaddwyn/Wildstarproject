using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Main.Portal
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the "Transport to Crimson Isle" prop (creature 70174) placed
    /// in Levian Bay. Destination is Crimson Isle's own character-creation spawn point (World 870) - see the
    /// remarks on <see cref="TransportToNorthernWildsEntityScript"/> for why.
    /// </summary>
    [ScriptFilterScriptName("TransportToCrimsonIsleEntityScript")]
    public class TransportToCrimsonIsleEntityScript : TeleportPortalEntityScript
    {
        protected override ushort DestinationWorldId => 870;
        protected override float DestinationX => -8261.398f;
        protected override float DestinationY => -995.471f;
        protected override float DestinationZ => -242.3648f;
    }
}
