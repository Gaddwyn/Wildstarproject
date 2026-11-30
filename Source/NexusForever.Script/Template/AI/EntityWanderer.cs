using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Entity.Movement.Command.Mode;
using NexusForever.Game.Static.Reputation;
using NexusForever.Script.Template.Event;

namespace NexusForever.Script.Template.AI
{
    /// <summary>
    /// Reusable idle-wander helper for creatures with no fixed patrol path (<see cref="ICreatureEntity.Spline"/>
    /// is null) - periodically walks to a random point near spawn so they don't stand perfectly still outside
    /// combat. Skipped for creatures friendly to either player faction (vendors, quest givers, guards) - only
    /// hostile/neutral wildlife wanders. Not itself a script - composed by scripts that forward their
    /// OnAddToMap/OnPositionEntityCommandFinalise calls to <see cref="ScheduleNext"/>.
    /// </summary>
    public class EntityWanderer
    {
        private const float WanderRadius = 8f;
        private const float WanderSpeed = 5f;
        private static readonly TimeSpan WanderIntervalMin = TimeSpan.FromSeconds(8);
        private static readonly TimeSpan WanderIntervalMax = TimeSpan.FromSeconds(18);

        private readonly ICreatureEntity entity;
        private readonly IScriptEventFactory eventFactory;
        private readonly IScriptEventManager eventManager;

        public EntityWanderer(ICreatureEntity entity, IScriptEventFactory eventFactory, IScriptEventManager eventManager)
        {
            this.entity       = entity;
            this.eventFactory = eventFactory;
            this.eventManager = eventManager;
        }

        /// <summary>
        /// Schedule the next wander leg. Call from OnAddToMap for the initial kick-off, and again from
        /// OnPositionEntityCommandFinalise (when the creature has no combat target) to keep the chain going.
        /// </summary>
        public void ScheduleNext()
        {
            if (entity.Spline != null)
                return;

            if (entity.GetDispositionTo(Faction.Exile) == Disposition.Friendly
                || entity.GetDispositionTo(Faction.Dominion) == Disposition.Friendly)
                return;

            var wanderEvent = eventFactory.CreateEvent<IEntityWanderEvent>();
            wanderEvent.Initialise(entity, WanderRadius, WanderSpeed);
            eventManager.EnqueueEvent(WanderIntervalMin, WanderIntervalMax, wanderEvent);
        }

        /// <summary>
        /// Cancel any pending wander leg and restore normal movement mode - call when combat starts.
        /// </summary>
        /// <remarks>
        /// The normal mode of a creature that walks is <see cref="ModeType.Walk"/>, the one that a wander leg sets. This used to set <see cref="ModeType.Free"/>: the position of an
        /// entity in that mode (or <see cref="ModeType.Swim"/>) gets a "float" height of 1.5708 added (<c>PositionCommandGroup.GetPosition</c>), stored back each time a movement ends,
        /// and the client plays the flying animation for it. Every creature that wandered and then fought rose by 1.5 m at the end of its first chase, 3 m at the end of the second,
        /// and stayed in the air (found with the user, from the chase traces of the Skeech Scratchers of the Northern Wilds: +3.1416 on the same position between two chases).
        /// </remarks>
        public void Cancel()
        {
            eventManager.CancelEvents<IEntityWanderEvent>();
            entity.MovementManager.SetMode(ModeType.Walk);
        }
    }
}
