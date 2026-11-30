using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "Dominion Cannon" (11251, "[PH] Dominion Cannon - Q3487 - Northern Wilds - First Cannon") that "Shellshock!" (3487) has the player overload, one of the four of Camp Icefury: once
    /// a player has overloaded it, it is gone for them (for a while).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Found with the user ("je dois court-circuiter les canons du dominion mais ça coince à 25%"): the log showed that the player activated the same cannon seven times, which each counted for the
    /// objective (and the client reads that objective as a checklist, see <c>QuestObjective</c>). The activation spell leaves the cannon as it was, so a cannon that can be used again counts
    /// again: four activations of one cannon did the objective of the four.
    /// </para>
    /// <para>
    /// TODO: not compared to retail. That the overloaded cannon disappears for the player (like the discoveries do) is a guess: the creature has an animation state of the quest (3487) that
    /// probably shows it overloaded, no part of the data tells what it looks like.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(11251)]
    public class DominionCannonEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private static readonly TimeSpan Respawn = TimeSpan.FromMinutes(10d);

        private IWorldEntity entity;

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            activator.DiscoveryManager.Uncover(entity, Respawn);
            activator.VisibilityUpdate();
        }
    }
}
