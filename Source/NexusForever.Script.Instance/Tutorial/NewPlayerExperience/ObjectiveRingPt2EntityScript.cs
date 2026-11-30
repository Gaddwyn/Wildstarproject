using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached to the 4th and final objective ring, which covers the last two entries of
    /// <see cref="ObjectiveRingEntityScript.ObjectiveChain"/> (index 3 and 4) since there is no 5th physical
    /// ring for them - see <see cref="ObjectiveRingEntityScript"/> remarks for the mapping rationale.
    /// </summary>
    [ScriptFilterScriptName("ObjectiveRingPt2EntityScript")]
    public class ObjectiveRingPt2EntityScript : IGridEntityScript, IOwnedScript<IWorldEntity>
    {
        private const float RangeCheckDistance = 4f;

        private readonly IGlobalQuestManager globalQuestManager;
        private ISimpleEntity simpleOwner;

        public ObjectiveRingPt2EntityScript(IGlobalQuestManager globalQuestManager)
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
            if (entity is not IPlayer player)
                return;

            ObjectiveRingEntityScript.CompleteObjective(player, globalQuestManager, 3);
            ObjectiveRingEntityScript.CompleteObjective(player, globalQuestManager, 4);

            // the ring prop has served its purpose once stepped into, remove it so it doesn't linger
            simpleOwner?.RemoveFromMap();
        }
    }
}
