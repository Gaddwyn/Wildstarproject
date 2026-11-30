using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the hoverboard race Finish Line prop (creature 73595).
    /// Completes objective index 3 of <see cref="HoverboardActivateEntityScript.ObjectiveChain"/> ("ride
    /// through the rings and reach the finish line").
    /// </summary>
    [ScriptFilterScriptName("HoverboardFinishLineEntityScript")]
    public class HoverboardFinishLineEntityScript : IGridEntityScript, IOwnedScript<IWorldEntity>
    {
        private const float RangeCheckDistance = 5f;

        private readonly IGlobalQuestManager globalQuestManager;

        public HoverboardFinishLineEntityScript(IGlobalQuestManager globalQuestManager)
        {
            this.globalQuestManager = globalQuestManager;
        }

        public void OnLoad(IWorldEntity owner)
        {
            owner.SetInRangeCheck(RangeCheckDistance);
        }

        public void OnEnterRange(IGridEntity entity)
        {
            if (entity is not IPlayer player)
                return;

            HoverboardActivateEntityScript.CompleteObjective(player, globalQuestManager, 3);
            player.Dismount();
        }
    }
}
