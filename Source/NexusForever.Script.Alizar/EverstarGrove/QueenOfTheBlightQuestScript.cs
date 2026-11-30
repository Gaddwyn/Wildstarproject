using System.Linq;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Attached to quest 6305 "Queen of the Blight". Its second objective (13520, QuestObjectiveType.VirtualCollect of VirtualItem 371 "Barkblight Queen's
    /// Viscera") is given by <see cref="BarkblightQueenEntityScript"/> when the queen dies, to the last player who hurt her. This completes it as soon as the
    /// first objective (9679, the kill) is, so that a character that killed the queen without being credited with the viscera is not stuck for good.
    /// </summary>
    /// <remarks>
    /// Checked in the log of 2026-10-14: a kill happened while the Script.Alizar assembly was unloaded (a hot reload that failed), so the entity script never
    /// ran, the kill counted (it is generic) and the viscera did not: Victor Lazarin had nothing to turn in. The viscera is looted from the queen and she has
    /// to die for the kill objective to count, so tying the two together loses nothing. Same pattern as <see cref="ArboretumQuestScript"/>.
    /// </remarks>
    [ScriptFilterOwnerId(6305)]
    public class QueenOfTheBlightQuestScript : IQuestScript, IOwnedScript<IQuest>
    {
        private const byte KillQueenObjectiveIndex = 0;
        private const byte VisceraObjectiveIndex = 1;

        private IQuest owner;

        public void OnLoad(IQuest owner)
        {
            this.owner = owner;

            // catches the characters that killed the queen before this script ran, OnObjectiveUpdate only reacts to updates from now on
            TryCollectViscera();
        }

        public void OnObjectiveUpdate(IQuestObjective objective)
        {
            if (objective.Index != KillQueenObjectiveIndex || !objective.IsComplete())
                return;

            TryCollectViscera();
        }

        private void TryCollectViscera()
        {
            IQuestObjective kill = owner.SingleOrDefault(o => o.Index == KillQueenObjectiveIndex);
            if (kill?.IsComplete() != true)
                return;

            IQuestObjective viscera = owner.SingleOrDefault(o => o.Index == VisceraObjectiveIndex);
            if (viscera == null || viscera.IsComplete())
                return;

            owner.Player.QuestManager.ObjectiveUpdate(viscera.ObjectiveInfo.Id, 1u);
        }
    }
}
