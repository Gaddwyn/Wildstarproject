using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Shows what Elderoot's death leaves behind (the fire on the crown of the tree, the ground fires of the Elderoot Refuge, the dead and weeping settlers,
    /// the fleeing settlers, the attack ships that circle in the sky) to the players that did quest 8784 "Everything You Ever Wanted to Know", and only
    /// once the cinematic of Elderoot's death is over.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The client data shows these creatures once quest 8784 is Achieved or Completed (Creature2.PrerequisiteIdVisibility 18402 and 10009, the same
    /// condition), which is the rule here. On top of it they are hidden for as long as the cinematic is played: for a character that did the quest already
    /// (the cinematic can be replayed), they would otherwise be there in the shots, and in the first play the quest is only achieved when the cinematic is
    /// over, which is when they must show up. The cinematic manager refreshes the player's visibility when a cinematic starts and when it ends.
    /// </para>
    /// <para>
    /// 46049 ground fires, 46016 to 46022 and 51365 the dead, 46056 and 46057 the weeping settlers, 46754 to 46757 the fleeing settlers, 36051 the attack
    /// ship, 30127 the fire on the crown, 28826 the scorched Livingroot Keepers (Creature2.PrerequisiteIdVisibility 10009, the same condition).
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(30127, 46049, 46016, 46017, 46018, 46019, 46020, 46021, 46022, 51365, 46056, 46057, 46754, 46755, 46756, 46757, 36051, 28826)]
    public class RefugeAftermathVisibilityEntityScript : ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        private const ushort QuestId = 8784;

        /// <summary>
        /// "GC037 - Elderoot Burns".
        /// </summary>
        private const ushort ElderootBurnsCinematicId = 37;

        public void OnLoad(IWorldEntity owner)
        {
        }

        /// <summary>
        /// Determines whether the specified <see cref="IGridEntity"/> can see this entity.
        /// </summary>
        public bool CanSeeMe(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player)
                return true;

            if (player.CinematicManager.CurrentCinematic?.CinematicId == ElderootBurnsCinematicId)
                return false;

            QuestState? state = player.QuestManager.GetQuestState(QuestId);
            return state is QuestState.Achieved or QuestState.Completed;
        }
    }
}
