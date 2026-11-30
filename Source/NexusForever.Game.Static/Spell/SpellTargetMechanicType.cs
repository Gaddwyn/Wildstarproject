namespace NexusForever.Game.Static.Spell
{
    /// <summary>
    /// This appears to be an indicator of the location at which target acquisition begins.
    /// </summary>
    /// <remarks>Unsure exactly how this works at this time. It appears to be an optimisation to allow for quicker, accurate selection. Needs investigation.</remarks>
    public enum SpellTargetMechanicType
    {
        Self            = 0,
        PrimaryTarget   = 1,
        SecondaryTarget = 2,

        /// <summary>
        /// An area at a position, thrown or dropped there (the grenades of the Weapon Lockbox, 957 spells: Boulder Throw, the traps, the meteors...). Their base spell names the creature
        /// of the area (Creature2IdPositionalAoe, mostly the "Hostile Invisible Unit for Fields" 4064).
        /// </summary>
        PositionalAoe   = 4
    }
}
