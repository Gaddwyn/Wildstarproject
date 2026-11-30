namespace NexusForever.Game.Static.PlayerPath
{
    /// <summary>
    /// Classifies the gameplay event that triggered a call into <see cref="PathMissionTypeEnum"/> style
    /// dispatch (see <see cref="Abstract.Entity.IPathManager"/>), mirroring the role
    /// <see cref="Quest.QuestObjectiveType"/> plays for the quest system - not a GameTable-sourced value,
    /// purely a code-level classification since Path mission subtypes don't share one enum the way quest
    /// objectives do.
    /// </summary>
    public enum PathMissionTrigger
    {
        KillCreature,
        ActivateEntity
    }
}
