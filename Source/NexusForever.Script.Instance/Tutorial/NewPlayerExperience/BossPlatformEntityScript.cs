using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the "Quest Lighting - Boss Platform" prop (creature 74987),
    /// which marks the platform the player must jump up to for "Deconstruct the Construct" (quest 10520,
    /// objective 21295, "Jump up to the platform").
    /// </summary>
    [ScriptFilterScriptName("BossPlatformEntityScript")]
    public class BossPlatformEntityScript : IGridEntityScript, IOwnedScript<IWorldEntity>
    {
        private const uint JumpUpObjectiveId = 21295;
        private const float RangeCheckDistance = 6f;

        public void OnLoad(IWorldEntity owner)
        {
            owner.SetInRangeCheck(RangeCheckDistance);
        }

        public void OnEnterRange(IGridEntity entity)
        {
            if (entity is not IPlayer player)
                return;

            player.QuestManager.ObjectiveUpdate(JumpUpObjectiveId, 1u);
        }
    }
}
