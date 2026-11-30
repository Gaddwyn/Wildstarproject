namespace NexusForever.Game.Static.Achievement
{
    // TODO: name more
    public enum AchievementType
    {
        KillCreatureEntry = 1,
        KillCreatureGroup = 2,
        QuestComplete     = 3,

        /// <summary>
        /// Checklist of quests (428 of the 436 achievements of this type, the 8 others have no checklist): each entry is a quest id, a quest completed ticks its entry.
        /// Found with "One Click Away: Everstar Grove" (3476, the quests 8970, 8977 and 8978).
        /// </summary>
        QuestChecklist    = 6,
        MapComplete       = 53,
        ItemConsume       = 80
    }
}
