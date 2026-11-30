namespace NexusForever.Game.Static.Quest
{
    [Flags]
    public enum QuestObjectiveFlags
    {
        None        = 0x0000,
        Sequential  = 0x0002,
        Hidden      = 0x0008,
        // confirmed via "Deconstruct the Construct" objective 21294 ("Jump through the Primal Manifestation",
        // Flags=0x0010): the real client UI shows this objective as "(Optional)" even though the existing
        // Optional (0x0020) bit below is unset, and every confirmed-required objective checked this session
        // never has this bit set either - a second, distinct "optional" flag
        Optional2   = 0x0010,
        Optional    = 0x0020,
        Unknown0200 = 0x0200
    }
}
