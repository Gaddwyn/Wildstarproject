using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Spell;
using NexusForever.GameTable;
using NexusForever.Script.Template.AI;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// The "Mysthoof Dawngrazer" (36165 of the herd of the Mystwood Forest, 45567 of the Bloodbloom Vale): the generic combat AI of ordinary wildlife (that is what these creatures had
    /// before, they idle-wander around their spawn point), except for the ones that <see cref="DawngrazerStampedeMapScript"/> sends running.
    /// </summary>
    /// <remarks>
    /// A runner is a summoned dawngrazer. It must not wander (the idle wander would start a leg of its own, 8 to 18 seconds after it appeared, and stop its run along its spline) and
    /// must not pick a fight with the player that it runs over or the one that hits it (<see cref="INoAggroScript"/>, otherwise it would chase them instead of running its lane).
    /// </remarks>
    [ScriptFilterCreatureId(36165, 45567)]
    public class DawngrazerEntityScript : CombatAI, INoAggroScript
    {
        protected override bool CanWander => true;

        public bool AggroDisabled => entity.SummonerGuid.HasValue;

        public DawngrazerEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            IGameTableManager gameTableManager,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager,
            IAssetManager assetManager)
            : base(spellParametersFactory, gameTableManager, eventFactory, eventManager, assetManager)
        {
        }

        public override void OnAddToMap(IBaseMap map)
        {
            // a runner goes straight to its lane, no wander
            if (entity.SummonerGuid.HasValue)
                return;

            base.OnAddToMap(map);
        }
    }
}
