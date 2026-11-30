using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Entity.Movement.Command.Mode;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.GameTable;
using NexusForever.Script.Template.AI;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;
using NexusForever.Script.Template.Filter.Dynamic;
using NexusForever.Shared;

namespace NexusForever.Script.Main.AI
{
    /// <summary>
    /// Combat AI for creatures with an authored patrol path (<see cref="Game.Abstract.Entity.ICreatureEntity.Spline"/>
    /// is not null) - same aggro/chase/auto-attack behaviour as <see cref="DefaultCombatAIEntityScript"/>, but
    /// out-of-combat movement follows the authored spline when it's usable, falling back to the same idle-wander
    /// behaviour when it isn't (see <see cref="TryLaunchAuthoredSpline"/>). Previously this creature class had a
    /// completely separate, non-CombatAI script with no combat behaviour at all, silently leaving every
    /// patrolling creature unable to react to being attacked.
    /// </summary>
    [ScriptFilterDynamic<IScriptFilterDynamicEntitySpline>]
    //[ScriptFilterIgnore]
    public class SplineAI : CombatAI
    {
        protected override bool CanWander => true;

        public SplineAI(
            IFactory<ISpellParameters> spellParametersFactory,
            IGameTableManager gameTableManager,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager,
            IAssetManager assetManager)
            : base(spellParametersFactory, gameTableManager, eventFactory, eventManager, assetManager)
        {
        }

        /// <summary>
        /// Invoked when <see cref="Game.Abstract.Entity.IGridEntity"/> is added to <see cref="IBaseMap"/>.
        /// </summary>
        public override void OnAddToMap(IBaseMap map)
        {
            if (TryLaunchAuthoredSpline())
                return;

            // authored spline data exists but isn't usable - fall back to the same idle wander the generic
            // fallback uses, instead of leaving the creature frozen at spawn forever
            base.OnAddToMap(map);
        }

        private bool TryLaunchAuthoredSpline()
        {
            if (entity.Spline == null)
                return false;

            // TODO: Rawaho, handle negative spline speed and additional modes...
            if (entity.Spline.Mode > SplineMode.CyclicReverse || entity.Spline.Speed == -1)
                return false;

            entity.MovementManager.SetMode(ModeType.Walk);
            entity.MovementManager.LaunchSpline(entity.Spline.SplineId, entity.Spline.Mode, entity.Spline.Speed, false);
            return true;
        }
    }
}
