using System.Linq;
using System.Numerics;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map.Search;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the Landscape Architect (creature 73422), Decorations
    /// Expert (creature 73662), Sky Specialist (creature 73663) and Music Manager (creature 73664) props of
    /// "A Claim to Stake" (quest 10525 Exile / 10526 Dominion), whose "Talk to..." objectives are
    /// QuestObjectiveType.TalkToTargetGroup/TalkTo.
    /// </summary>
    /// <remarks>
    /// These 4 creatures are cast-to-activate props, not dialogue NPCs: their real Creature2Entry has
    /// ActivateSpellCastTime=2000, ActivateSpellMaxRange=5, a LocalizedTextIdActivateSpellText and a
    /// Spell4VisualGroupIdActivateSpell set (confirmed via direct GameTable dump, cross-checked against
    /// Dorian Walker/73491 - a real dialogue NPC - which has all 4 of those fields zeroed instead). An
    /// earlier attempt checked for a ClientEntityInteract packet (the dialogue-NPC interaction, event=37),
    /// which the real client genuinely never sends for these 4 - because that was always the wrong packet to
    /// expect: like <see cref="ExplosiveMineEntityScript"/> and the hologram projectors, these use
    /// ClientActivateUnitCast (OnActivate/OnActivateCast below), which is what the reference client footage
    /// actually shows (a 2s cast on 'F', then the ActivateSpell's text/visual play - the dialogue-looking
    /// bubble and the construction animation the player sees are that spell's own client-side text/visual,
    /// not a real talk-to dialogue window).
    /// </remarks>
    /// <remarks>
    /// The Update()-driven proximity fallback below predates that discovery and is kept as a safety net in
    /// case activation doesn't fire for some placement, sharing the same `triggered` guard so only one path
    /// ever progresses the objectives.
    /// </remarks>
    /// <remarks>
    /// Owned as <see cref="ICreatureEntity"/>, not <see cref="IWorldEntity"/>: these 4 creatures spawn as
    /// <see cref="INonPlayerEntity"/>, whose <c>Initialise()</c> (via <c>CreatureEntity</c>) re-resolves and
    /// overwrites the entity's scriptCollection using an <c>IOwnedScript&lt;ICreatureEntity&gt;</c> filter,
    /// discarding the <c>IOwnedScript&lt;IWorldEntity&gt;</c> collection <c>WorldEntity.Initialise()</c> set up
    /// moments earlier. A script declaring the wrong owner type still gets constructed and OnLoad still fires
    /// (against that discarded collection), but it's never reachable from the entity's real scriptCollection
    /// afterwards, so Update()/OnActivate/etc. silently never invoke it again - confirmed live by comparing
    /// against <see cref="ExplosiveMineEntityScript"/> (a IWorldEntity-owned script on a non-creature prop,
    /// which ticks normally) and by an unconditional RemoveFromMap() diagnostic in Update() that never fired
    /// despite 25+ seconds and confirmed map/cell placement.
    /// </remarks>
    [ScriptFilterScriptName("TalkToOnApproachEntityScript")]
    public class TalkToOnApproachEntityScript : IWorldEntityScript, IOwnedScript<ICreatureEntity>, ISearchCheck<IPlayer>
    {
        private const float RangeCheckDistance = 10f;

        private readonly IAssetManager assetManager;

        private IWorldEntity entity;
        private bool triggered;

        public TalkToOnApproachEntityScript(IAssetManager assetManager)
        {
            this.assetManager = assetManager;
        }

        public void OnLoad(ICreatureEntity owner)
        {
            entity = owner;
        }

        public bool CheckEntity(IPlayer player)
        {
            return Vector3.Distance(entity.Position, player.Position) < RangeCheckDistance;
        }

        public void OnActivate(IPlayer activator)
        {
            Trigger(activator);
        }

        public void OnActivateCast(IPlayer activator)
        {
            Trigger(activator);
        }

        public void Update(double lastTick)
        {
            if (triggered)
                return;

            IPlayer player = entity.Map.Search(entity.Position, RangeCheckDistance, this).FirstOrDefault();
            if (player == null)
                return;

            Trigger(player);
        }

        private void Trigger(IPlayer player)
        {
            if (triggered)
                return;

            triggered = true;

            // matches the same objective updates ClientEntityInteractionHandler performs on a real click
            player.QuestManager.ObjectiveUpdate(QuestObjectiveType.ActivateEntity, entity.CreatureId, 1u);
            player.QuestManager.ObjectiveUpdate(QuestObjectiveType.TalkTo, entity.CreatureId, 1u);
            foreach (uint targetGroupId in assetManager.GetTargetGroupsForCreatureId(entity.CreatureId) ?? Enumerable.Empty<uint>())
                player.QuestManager.ObjectiveUpdate(QuestObjectiveType.TalkToTargetGroup, targetGroupId, 1u);
        }
    }
}
