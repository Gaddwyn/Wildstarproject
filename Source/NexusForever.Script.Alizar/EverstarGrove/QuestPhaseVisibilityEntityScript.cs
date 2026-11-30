using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.GameTable.Model;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Shows the Everstar Grove creatures that exist once per stage of the Elderoot quest chain only to the players that are in that
    /// stage, using the creature's own <c>Creature2.PrerequisiteIdVisibility</c> from the client data. The Northern Wilds creatures
    /// that are in the same case (the Deadeye Brightland of Camp Icefury, Bartol Sunward and the M.A.C.) are listed too.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Retail has one Creature2 per stage for these NPCs (eg. Queen Myala Everstar is 27730 before quest 6302 is done, 28789 until
    /// quest 8784 is done, 28843 after it, and 28869 at the forward camp once quest 6312 is done), each at its own spot and gated by
    /// a quest state prerequisite. The server does not apply <c>PrerequisiteIdVisibility</c> in general (see the TODO in
    /// <c>Player.CanSeeEntity</c>), which would show every stage of every NPC at once, so it is applied here for the creatures of this
    /// chain only. Creatures whose prerequisite uses a type the server can't evaluate (eg. <c>QuestObjective</c>) are deliberately not
    /// listed: they would be hidden for everybody.
    /// </para>
    /// <para>
    /// Quest state changes re-evaluate visibility through <c>Player.VisibilityUpdate</c> (quest accept, objective progress, completion).
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(
        // already part of the retail sniff
        27730, 28812, 36326, 36328, 36329, 46139, 46142,
        // stages that the sniff does not contain (see the end of EverstarGrove.sql)
        28789, 28843, 28869, 46153, 46607, 27732, 72021,
        // Livingroot Menders (quest 6306) and Infected Alchemists (quest 6297), gated on IsObjectiveActive
        // (Elderoot Fire, the burning top of Elderoot, and the rest of the refuge after Elderoot's death are in RefugeAftermathVisibilityEntityScript)
        36125, 36124, 28278, 45535, 45537,
        // Northern Wilds: Deadeye Brightland of Camp Icefury (quest 3673 achieved), Bartol Sunward (quest 3668 achieved), M.A.C. (level 1 only), see the end of NorthernWilds.sql,
        // and the captive Exile soldiers that are there until quest 3781 is completed
        12959, 12737, 54658, 12537, 21015, 21016, 50668)]
    public class QuestPhaseVisibilityEntityScript : ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        private readonly IPrerequisiteManager prerequisiteManager;

        private IWorldEntity entity;

        public QuestPhaseVisibilityEntityScript(
            IPrerequisiteManager prerequisiteManager)
        {
            this.prerequisiteManager = prerequisiteManager;
        }

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        /// <summary>
        /// Determines whether the specified <see cref="IGridEntity"/> can see this entity.
        /// </summary>
        public bool CanSeeMe(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player)
                return true;

            PrerequisiteEntry prerequisite = entity?.CreatureInfo?.PrerequisiteVisibilityEntry;
            if (prerequisite == null)
                return true;

            return prerequisiteManager.Meets(player, prerequisite.Id);
        }
    }
}
