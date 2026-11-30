using System.Linq;
using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Entity.Movement.Command;
using NexusForever.Game.Abstract.Entity.Movement.Command.Position;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Static.Entity.Movement.Command.Mode;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.GameTable;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "Spatial Anomaly" (12535) of the quest 4526: it floats away from the ship wreckage near Settler's Reach when a player comes close, and goes back after a while.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The client data has the path (Spline2 3377, 221 units: it starts at the wreckage, 4.5 units from the marker of the first objective, rises 47 units in a wide curve and ends hovering
    /// around (4577, -670, -5778)) but nothing about what makes the anomaly leave, how fast, or whether it comes back: that it moves away from a player within
    /// <see cref="TriggerRange"/>, at <see cref="FlightSpeed"/>, stays up for <see cref="HoverTime"/> and returns the same way, is a guess. The quest objectives are in <see cref="SpatialAnomalyQuestScript"/>.
    /// </para>
    /// <para>
    /// The green residue that the anomaly leaves on its way (<see cref="AnomalyResidueEntityScript"/>, creature 14014: walking through it boosts the jump, which the video of the quests of the zone
    /// says is how the platforms up to the Eldan statue are climbed) is summoned by the anomaly when it enters the world, one at some nodes of the spline (the flight is the climb: from the foot of the
    /// cliff at node 12 it goes up 37 units in 50). Only the players that are on the quest see them. Where they are is a guess: the sniff has none.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(12535)]
    public class SpatialAnomalyEntityScript : INonPlayerScript, IOwnedScript<ICreatureEntity>
    {
        private const ushort FlightSplineId = 3377;

        // "Residual Anomaly Effect - Green"
        private const uint ResidueCreatureId = 14014;

        // the nodes of the spline where there is residue: from the start to the foot of the cliff (12) and up to the summit (22 to 24), and how far under the node the ground is
        private static readonly int[] ResidueNodes = [2, 4, 6, 8, 10, 12, 13, 14, 16, 18, 20, 21, 22, 24];
        private const float ResidueDrop = 1.2f;

        private const float TriggerRange = 14f;
        private const float FlightSpeed  = 6f;
        private const float ReturnSpeed  = 10f;

        private static readonly TimeSpan HoverTime = TimeSpan.FromSeconds(8d);

        private enum Phase
        {
            Idle,
            Flying,
            Hovering,
            Returning
        }

        private readonly IScriptEventFactory eventFactory;
        private readonly IScriptEventManager eventManager;
        private readonly ICreatureInfoManager creatureInfoManager;
        private readonly IGameTableManager gameTableManager;

        private ICreatureEntity entity;
        private Phase phase = Phase.Idle;

        public SpatialAnomalyEntityScript(
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager,
            ICreatureInfoManager creatureInfoManager,
            IGameTableManager gameTableManager)
        {
            this.eventFactory        = eventFactory;
            this.eventManager        = eventManager;
            this.creatureInfoManager = creatureInfoManager;
            this.gameTableManager    = gameTableManager;
        }

        public void OnLoad(ICreatureEntity owner)
        {
            entity = owner;
            entity.SetInRangeCheck(TriggerRange);
        }

        public void Update(double lastTick)
        {
            eventManager.Update(lastTick);
        }

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is added to <see cref="IBaseMap"/>: the anomaly leaves its residue along its way.
        /// </summary>
        public void OnAddToMap(IBaseMap map)
        {
            ICreatureInfo residue = creatureInfoManager.GetCreatureInfo(ResidueCreatureId);
            if (residue == null)
                return;

            Vector3[] nodes = gameTableManager.Spline2Node.Entries
                .Where(n => n.SplineId == FlightSplineId)
                .OrderBy(n => n.Ordinal)
                .Select(n => new Vector3(n.Position0, n.Position1, n.Position2))
                .ToArray();

            foreach (int index in ResidueNodes)
            {
                if (index >= nodes.Length)
                    continue;

                Vector3 position = nodes[index] - new Vector3(0f, ResidueDrop, 0f);
                entity.SummonFactory.Summon(residue, position, Vector3.Zero);
            }
        }

        public void OnEnterRange(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer || phase != Phase.Idle)
                return;

            entity.MovementManager.SetMode(ModeType.Free);
            entity.MovementManager.LaunchSpline(FlightSplineId, SplineMode.OneShot, FlightSpeed, false);

            // set after the launch: launching ends the position command that was running, which is reported to OnEntityCommandFinalise
            phase = Phase.Flying;
        }

        /// <summary>
        /// Invoked when an <see cref="IEntityCommand"/> has finalised: the end of the flight is the start of the hover, the end of the return the start of the wait.
        /// </summary>
        public void OnEntityCommandFinalise(IEntityCommand command)
        {
            if (command is not IPositionCommand)
                return;

            switch (phase)
            {
                case Phase.Flying:
                    phase = Phase.Hovering;

                    IActionScriptEvent returnEvent = eventFactory.CreateEvent<IActionScriptEvent>();
                    returnEvent.Initialise(Return);
                    eventManager.EnqueueEvent(HoverTime, returnEvent);
                    break;
                case Phase.Returning:
                    phase = Phase.Idle;
                    break;
            }
        }

        private void Return()
        {
            if (phase != Phase.Hovering)
                return;

            entity.MovementManager.LaunchSpline(FlightSplineId, SplineMode.OneShotReverse, ReturnSpeed, false);
            phase = Phase.Returning;
        }
    }
}
