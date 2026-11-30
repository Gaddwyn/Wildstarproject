using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Shows each player the state of Elderoot's tree that matches their progress in the quest chain.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The tree of Everstar Grove is not a creature: it is a prop of the map (id 1616496, model Cine_EverstarGrove_ElderrootAwakened_EXPORT_elderoot.m3,
    /// placed at the origin of the Elderoot cinematics). Like a door, an active prop is animated by an entity bound to it (<c>ActivePropId</c>), whose
    /// stand state picks the "AP_StateN_Idle" animation of the prop's model: State1 is the awake tree, State2 the dead, burnt one that no longer moves.
    /// The transitions between them, "AP_State1_State2" being the cinematic of quest 8784, are the sequences "Cinematic_Misc_19" and "Cinematic_Misc_20".
    /// </para>
    /// <para>
    /// Two entities are bound to the prop (see the end of EverstarGrove.sql), one per state. The server has one prop but players are at different points of
    /// the quest, so each player is only shown the entity of their own state: the awake one between quests 6302 and 8784 (the window of Elderoot's
    /// holographic head), the dead one once 8784 is achieved. The prop shows no entity before: its default state.
    /// </para>
    /// <para>
    /// TODO: this follows from the model's sequence table and the way the door entities work, it has not been compared to retail.
    /// </para>
    /// </remarks>
    [ScriptFilterActivePropId(1616496)]
    public class ElderootPropEntityScript : ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        /// <summary>
        /// Quest 6302 achieved or completed and quest 8784 not achieved yet, the same as the visibility of Elderoot's holographic head.
        /// </summary>
        private const uint PrerequisiteAwake = 38934u;

        /// <summary>
        /// Quest 8784 achieved or completed, the same as the visibility of the Elderoot Fire creature.
        /// </summary>
        private const uint PrerequisiteDead = 10009u;

        private readonly IPrerequisiteManager prerequisiteManager;

        private IWorldEntity entity;

        public ElderootPropEntityScript(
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

            return prerequisiteManager.Meets(player, entity.StandState == StandState.State2 ? PrerequisiteDead : PrerequisiteAwake);
        }
    }
}
