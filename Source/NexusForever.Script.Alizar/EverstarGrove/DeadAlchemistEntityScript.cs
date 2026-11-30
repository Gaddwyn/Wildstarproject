using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the "Dead Alchemist" corpse placements (creature 28959,
    /// Spell4IdActivate00=1817 resolving to "Extracting Vitalus Serum") inside Exo-Lab 71: The Arboretum.
    /// Quest 6438 "The Serum is the Life" objective 9908 is QuestObjectiveType.VirtualCollect against
    /// VirtualItem 108 ("Vitalus Serum", Count 3) and its reward pane target group is 3301, [28959, 50876].
    /// </summary>
    /// <remarks>
    /// <para>
    /// This script used to count the VirtualCollect itself and to remove the corpse when the extraction began. That left the quest stuck: the
    /// other objective of the quest (10022, the hidden ActivateTargetGroupChecklist on the same target group) progresses when the extraction
    /// succeeds (<c>WorldEntity.OnActivateSuccess</c>), which never happened for a corpse that was already gone. The quest showed the full
    /// serum count and never reached its last objective.
    /// </para>
    /// <para>
    /// The collection is generic now: <c>WorldEntity.OnActivateSuccess</c> counts every VirtualCollect objective whose reward pane target group
    /// holds the creature, then the checklist one, and hides the corpse for the player that extracted it (it comes back for them later).
    /// The script is kept because the placements are attached to it by name in the database.
    /// </para>
    /// </remarks>
    [ScriptFilterScriptName("DeadAlchemistEntityScript")]
    public class DeadAlchemistEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        public void OnLoad(IWorldEntity owner)
        {
        }
    }
}
