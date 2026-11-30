using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Movement.Command;
using NexusForever.Game.Abstract.Entity.Movement.Command.Position;
using NexusForever.Game.Abstract.Map;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Makes the "Fleeing Everstar Settler" creatures (46754 to 46757, "Fluff - Elderoot is dead") of the burning Elderoot Refuge run around in a panic.
    /// </summary>
    /// <remarks>
    /// <para>
    /// They are visible once quest 8784 is turned in (see <see cref="RefugeAftermathVisibilityEntityScript"/>). The
    /// generic idle wander of <c>EntityWanderer</c> does not move them: it skips creatures that are friendly to a player faction, and its legs are slow
    /// and 8 to 18 seconds apart. These run short, fast legs one after the other near their spawn point.
    /// </para>
    /// <para>
    /// TODO: how retail makes them flee is not known (no sniffed movement), this only looks like panic.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(46754, 46755, 46756, 46757)]
    public class FleeingSettlerEntityScript : INonPlayerScript, IOwnedScript<ICreatureEntity>
    {
        private const float PanicRadius = 14f;
        private const float PanicSpeed  = 9f;

        private static readonly TimeSpan LegIntervalMin = TimeSpan.FromSeconds(0.5d);
        private static readonly TimeSpan LegIntervalMax = TimeSpan.FromSeconds(2.5d);

        private readonly IScriptEventFactory eventFactory;
        private readonly IScriptEventManager eventManager;

        private ICreatureEntity entity;

        public FleeingSettlerEntityScript(
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager)
        {
            this.eventFactory = eventFactory;
            this.eventManager = eventManager;
        }

        public void OnLoad(ICreatureEntity owner)
        {
            entity = owner;
        }

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is added to <see cref="IBaseMap"/>.
        /// </summary>
        public void OnAddToMap(IBaseMap map)
        {
            ScheduleNextLeg();
        }

        /// <summary>
        /// Invoked when an <see cref="IEntityCommand"/> has finalised, the end of a leg starts the next one.
        /// </summary>
        public void OnEntityCommandFinalise(IEntityCommand command)
        {
            if (command is IPositionCommand)
                ScheduleNextLeg();
        }

        private void ScheduleNextLeg()
        {
            var leg = eventFactory.CreateEvent<IEntityWanderEvent>();
            leg.Initialise(entity, PanicRadius, PanicSpeed);
            eventManager.EnqueueEvent(LegIntervalMin, LegIntervalMax, leg);
        }
    }
}
