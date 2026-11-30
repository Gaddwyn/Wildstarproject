using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the mushroom placements (creature 28073 "Everstar Mushroom",
    /// EverstarGrove.sql - originally creature 36254 "Psygill Mushroom", swapped after 36254's own client data
    /// was confirmed broken/unusable for interaction) inside Exo-Lab 71: The Arboretum. Quest 7499/8804
    /// "The Arboretum" is a QuestObjectiveType.VirtualCollect against VirtualItem 383 ("Psygill Mushroom") -
    /// this objective type has no completion path anywhere in the codebase (confirmed: the enum value is
    /// declared but never referenced by any ObjectiveUpdate call).
    /// </summary>
    [ScriptFilterScriptName("PsygillMushroomEntityScript")]
    public class PsygillMushroomEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private const uint PsygillMushroomVirtualItemId = 383;

        private IWorldEntity entity;

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        public void OnActivate(IPlayer activator)
        {
            Collect(activator);
        }

        public void OnActivateCast(IPlayer activator)
        {
            Collect(activator);
        }

        private void Collect(IPlayer activator)
        {
            activator.QuestManager.ObjectiveUpdate(QuestObjectiveType.VirtualCollect, PsygillMushroomVirtualItemId, 1u);
            entity.RemoveFromMap();
        }
    }
}
