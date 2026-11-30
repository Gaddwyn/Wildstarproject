using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the 3 "Primal Manifestation" props (creature 73500) used
    /// by the "Jump through the Primal Manifestation" objective (21294, Count 3) of "Deconstruct the
    /// Construct" (quest 10520).
    /// </summary>
    /// <remarks>
    /// TODO: the client's own ActivateTargetGroupChecklist objective type (declared for this objective)
    /// expects the creature to cast a spell with an Activate effect, but creature 73500 has no
    /// Spell4IdActivate00 set - so instead this progresses the objective directly by id via a range check,
    /// which achieves the same player-facing result ("jump through" = get close to each manifestation).
    /// </remarks>
    [ScriptFilterScriptName("PrimalManifestationEntityScript")]
    public class PrimalManifestationEntityScript : IGridEntityScript, IOwnedScript<IWorldEntity>
    {
        private const uint JumpThroughObjectiveId = 21294;
        private const float RangeCheckDistance = 4f;

        public void OnLoad(IWorldEntity owner)
        {
            owner.SetInRangeCheck(RangeCheckDistance);
        }

        public void OnEnterRange(IGridEntity entity)
        {
            if (entity is not IPlayer player)
                return;

            player.QuestManager.ObjectiveUpdate(JumpThroughObjectiveId, 1u);
        }
    }
}
