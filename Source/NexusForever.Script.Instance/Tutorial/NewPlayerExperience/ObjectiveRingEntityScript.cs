using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.Reputation;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via the `entity_script` table) to the objective ring props used to guide players
    /// through the New Player Experience tutorial.
    /// </summary>
    /// <remarks>
    /// TODO: the exact ring-to-objective correspondence is unconfirmed - there is no reference data for it.
    /// This maps each ring's `QuestChecklistIdx` (0, 1, 2) directly onto the position of the matching
    /// objective in the quest's own objective array, since that's the only ordering signal available.
    /// The 4th physical entity (<see cref="ObjectiveRingPt2EntityScript"/>) covers the two remaining
    /// objectives (index 3 and 4) that don't have a dedicated ring.
    /// </remarks>
    [ScriptFilterScriptName("ObjectiveRingEntityScript")]
    public class ObjectiveRingEntityScript : IGridEntityScript, IOwnedScript<IWorldEntity>
    {
        // "Navigating Nexus", Exile variant
        private const ushort ExileQuestId    = 10513;
        // "Navigating Nexus", Dominion variant
        private const ushort DominionQuestId = 10521;

        // "Navigating Nexus" objective chain, in array order, (Exile id, Dominion id)
        internal static readonly (uint Exile, uint Dominion)[] ObjectiveChain =
        {
            (21271, 21300), // move into the first blue circle
            (21279, 21301), // move into the second blue circle
            (21280, 21302), // hold RMB (rotate camera) hint
            (21272, 21303), // move into the third blue circle
            (21289, 21304), // "press key to see a Direction Arrow" hint
        };

        private const float RangeCheckDistance = 4f;

        private readonly IGlobalQuestManager globalQuestManager;
        private ISimpleEntity simpleOwner;

        public ObjectiveRingEntityScript(IGlobalQuestManager globalQuestManager)
        {
            this.globalQuestManager = globalQuestManager;
        }

        public void OnLoad(IWorldEntity owner)
        {
            simpleOwner = owner as ISimpleEntity;
            owner.SetInRangeCheck(RangeCheckDistance);
        }

        public void OnEnterRange(IGridEntity entity)
        {
            if (entity is not IPlayer player || simpleOwner == null)
                return;

            CompleteObjective(player, globalQuestManager, simpleOwner.QuestChecklistIdx);

            // the ring prop has served its purpose once stepped into, remove it so it doesn't linger
            simpleOwner.RemoveFromMap();
        }

        /// <summary>
        /// Grant the faction-appropriate "Navigating Nexus" tutorial quest if the player doesn't already
        /// have it, since this tutorial section has no in-world quest giver to accept it from.
        /// </summary>
        internal static void EnsureTutorialQuestActive(IPlayer player, IGlobalQuestManager globalQuestManager)
        {
            ushort questId = player.Faction1 == Faction.Dominion ? DominionQuestId : ExileQuestId;
            if (player.QuestManager.GetQuestState(questId) != null)
                return;

            IQuestInfo info = globalQuestManager.GetQuestInfo(questId);
            if (info == null)
                return;

            player.QuestManager.QuestAdd(info);
        }

        /// <summary>
        /// Progress the single objective in <see cref="ObjectiveChain"/> at the given index for the player's
        /// faction quest variant, auto-completing the quest once every objective is done since this tutorial
        /// quest has no in-world receiver creature to hand it in to.
        /// </summary>
        internal static void CompleteObjective(IPlayer player, IGlobalQuestManager globalQuestManager, int chainIndex)
        {
            EnsureTutorialQuestActive(player, globalQuestManager);

            ushort questId = player.Faction1 == Faction.Dominion ? DominionQuestId : ExileQuestId;

            if (chainIndex >= 0 && chainIndex < ObjectiveChain.Length)
            {
                uint objectiveId = player.Faction1 == Faction.Dominion
                    ? ObjectiveChain[chainIndex].Dominion
                    : ObjectiveChain[chainIndex].Exile;

                player.QuestManager.ObjectiveUpdate(objectiveId, 1u);
            }

            if (player.QuestManager.GetQuestState(questId) == QuestState.Achieved)
                player.QuestManager.QuestCompleteAuto(questId);
        }
    }
}
