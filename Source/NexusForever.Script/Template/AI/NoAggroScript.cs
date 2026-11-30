namespace NexusForever.Script.Template.AI
{
    /// <summary>
    /// Implemented by an entity script that deals with a creature by itself, to stop <see cref="CombatAI"/> (including the generic
    /// fallback and <c>SplineAI</c>, which can still attach next to it) from ever aggroing, chasing or auto-attacking with that creature.
    /// </summary>
    /// <remarks>
    /// Meant for hazards that are hostile in the client data but are not supposed to fight (eg. the Eldan Security Beams of the
    /// Arboretum, which only hurt what touches them) - they still patrol their spline, they just never pick a target.
    /// </remarks>
    public interface INoAggroScript
    {
        /// <summary>
        /// Whether <see cref="CombatAI"/> must ignore every aggro attempt on the owning creature.
        /// </summary>
        bool AggroDisabled { get; }
    }
}
