using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to Phineas T. Rotostar (creature 73421), who serves as the
    /// EnterArea target for "A Claim to Stake" (quest 10525, objective 21382, "Find Phineas T. Rotostar in
    /// Protostar's Model Skyplot"). <see cref="NexusForever.Game.Static.Quest.QuestObjectiveType.EnterArea"/>
    /// isn't driven by any existing generic system, so this progresses the objective directly by id once the
    /// player is close enough to have "found" him, mirroring <see cref="ObjectiveRingEntityScript"/>.
    /// </summary>
    [ScriptFilterScriptName("PhineasRotostarEntityScript")]
    public class PhineasRotostarEntityScript : IGridEntityScript, IOwnedScript<ICreatureEntity>
    {
        private const uint FindObjectiveId = 21382;
        private const float RangeCheckDistance = 8f;

        public void OnLoad(ICreatureEntity owner)
        {
            owner.SetInRangeCheck(RangeCheckDistance);
        }

        public void OnEnterRange(IGridEntity entity)
        {
            if (entity is not IPlayer player)
                return;

            player.QuestManager.ObjectiveUpdate(FindObjectiveId, 1u);
        }
    }
}
