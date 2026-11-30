using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the "Holoring" props (creature 73416) marking the hoverboard
    /// race course. Each ring despawns once the player passes through it.
    /// </summary>
    [ScriptFilterScriptName("HoloringEntityScript")]
    public class HoloringEntityScript : IGridEntityScript, IOwnedScript<IWorldEntity>
    {
        private const float RangeCheckDistance = 4f;

        private IWorldEntity owner;

        public void OnLoad(IWorldEntity owner)
        {
            this.owner = owner;
            owner.SetInRangeCheck(RangeCheckDistance);
        }

        public void OnEnterRange(IGridEntity entity)
        {
            if (entity is not IPlayer)
                return;

            owner.RemoveFromMap();
        }
    }
}
