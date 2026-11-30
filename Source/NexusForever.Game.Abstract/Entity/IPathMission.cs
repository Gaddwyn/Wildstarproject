using NexusForever.Database.Character;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IPathMission : IDatabaseCharacter
    {
        ulong CharacterId { get; }
        uint PathMissionId { get; }
        Static.PlayerPath.PathMissionState State { get; set; }

        /// <summary>
        /// First-pass usage: for the "Creature2Id/TargetGroupId + Count" mission shapes (eg.
        /// <see cref="GameTable.Model.PathExplorerActivateEntry"/>), this is a plain progress counter toward
        /// that Count, not a per-slot bitmask - the real bit semantics of the network protocol's
        /// ObjectiveCompletionFlags are unconfirmed for checklist-shaped subtypes and will need revisiting
        /// once verified against real client behaviour.
        /// </summary>
        uint ObjectiveCompletionFlags { get; set; }

        bool Completed { get; set; }
    }
}
