using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.Reputation;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;
using NexusForever.Game.Abstract.Entity.Creature;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the Hoverboard Hologram Projector prop (creature 73419) that
    /// starts the hoverboard section of the "Navigating Nexus" tutorial (quest 10527 Exile / 10532 Dominion).
    /// </summary>
    /// <remarks>
    /// This quest, like the earlier ring tutorial, has no in-world quest giver or receiver, so it's granted
    /// and auto-completed the same way. TODO: objectives 21321/21322/21352/21353 ("jump onto the high
    /// platform" / "double-jump") describe player input (jumping) that can't be detected server-side. They're
    /// approximated as completing on proximity to the projector, since reaching it already implies the player
    /// made it up onto the platform. Objective 21324/21354 ("activate") uses the real `OnActivate` hook fired
    /// by the client's interact/right-click action, same as the actual client-side trigger, and additionally
    /// grants the player their first hoverboard - the real client data ties creature 73419's activation to
    /// item 92791/92792 ("Hoverboard (Exile/Dominion) Package"), whose spell unlocks (86989/87055) and
    /// summons (86988/87054) the faction hoverboard mount, so those are cast here directly. Activation also
    /// removes the "Barrier" prop (creature 73610) blocking the path to the ring course, since nothing else
    /// in the authored content ever clears it.
    /// </remarks>
    /// <remarks>
    /// The mount is granted for the duration of this tutorial section only ("I may be able to pull a few
    /// strings on your behalf..." - a one-time favour, not a permanent gift) - it's created and seated
    /// directly without casting the "Unlock" spell, so it never gets added to the player's permanent mount
    /// list in the first place. It's removed again in <see cref="HoverboardFinishLineEntityScript"/> once
    /// the player crosses the finish line.
    /// </remarks>
    [ScriptFilterScriptName("HoverboardActivateEntityScript")]
    public class HoverboardActivateEntityScript : IGridEntityScript, IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // "Navigating Nexus" part 2, Exile variant
        internal const ushort ExileQuestId    = 10527;
        // "Navigating Nexus" part 2, Dominion variant
        internal const ushort DominionQuestId = 10532;

        // objective chain, in array order, (Exile id, Dominion id)
        internal static readonly (uint Exile, uint Dominion)[] ObjectiveChain =
        {
            (21321, 21352), // jump onto the high platform
            (21322, 21353), // double-jump in mid-air
            (21324, 21354), // activate the hoverboard hologram (creature 73419)
            (21323, 21355), // ride through the rings and reach the finish line
            (21325, 21356), // activate the combat hologram (creature 73735)
        };

        // "Hoverboard (Exile/Dominion) - Mount Spell" data (Spell4Id, CreatureId, VehicleId, ItemDisplayId) -
        // mirrors what SpellEffectHandler.HandleEffectSummonMount does, applied directly rather than through
        // a real cast: that spell has a 1.5s cast time, and something about casting it from this script
        // wasn't reliably completing (the mount was granted to the mount list but the player was never seated).
        private const uint ExileMountSpellId       = 86988;
        private const uint ExileMountCreatureId    = 58978;
        private const uint ExileMountVehicleId     = 411;
        private const uint ExileMountItemDisplayId = 8684;

        private const uint DominionMountSpellId       = 87054;
        private const uint DominionMountCreatureId    = 58978;
        private const uint DominionMountVehicleId     = 411;
        private const uint DominionMountItemDisplayId = 8719;

        // "Riding License - Riding Skill 1" / "Mount Sprint" - required for the player to actually be able
        // to ride/sprint on a freshly summoned mount
        private const uint RidingLicenseSpellId = 52539;
        private const uint MountSprintSpellId   = 80530;

        // "Barrier" prop blocking the path to the ring course
        private const uint BarrierCreatureId = 73610;

        private const float RangeCheckDistance = 5f;

        private readonly IGlobalQuestManager globalQuestManager;
        private readonly IFactory<ISpellParameters> spellParametersFactory;
        private readonly IEntityFactory entityFactory;
        private readonly ICreatureInfoManager creatureInfoManager;

        public HoverboardActivateEntityScript(IGlobalQuestManager globalQuestManager, IFactory<ISpellParameters> spellParametersFactory, IEntityFactory entityFactory, ICreatureInfoManager creatureInfoManager)
        {
            this.globalQuestManager = globalQuestManager;
            this.spellParametersFactory = spellParametersFactory;
            this.entityFactory = entityFactory;
            this.creatureInfoManager = creatureInfoManager;
        }

        public void OnLoad(IWorldEntity owner)
        {
            owner.SetInRangeCheck(RangeCheckDistance);
        }

        public void OnEnterRange(IGridEntity entity)
        {
            if (entity is not IPlayer player)
                return;

            CompleteObjective(player, globalQuestManager, 0);
            CompleteObjective(player, globalQuestManager, 1);
        }

        public void OnActivate(IPlayer activator)
        {
            GrantHoverboard(activator);
            RemoveBarrier(activator);
            CompleteObjective(activator, globalQuestManager, 2);
        }

        public void OnActivateCast(IPlayer activator)
        {
            GrantHoverboard(activator);
            RemoveBarrier(activator);
            CompleteObjective(activator, globalQuestManager, 2);
        }

        private void GrantHoverboard(IPlayer player)
        {
            bool dominion = player.Faction1 == Faction.Dominion;

            if (!player.CanMount())
                return;

            uint spellId       = dominion ? DominionMountSpellId : ExileMountSpellId;
            uint creatureId    = dominion ? DominionMountCreatureId : ExileMountCreatureId;
            uint vehicleId     = dominion ? DominionMountVehicleId : ExileMountVehicleId;
            uint itemDisplayId = dominion ? DominionMountItemDisplayId : ExileMountItemDisplayId;

            IMountEntity mount = entityFactory.CreateEntity<IMountEntity>();
            mount.Initialise(player, spellId, creatureInfoManager.GetCreatureInfo(creatureId), vehicleId, itemDisplayId);
            mount.EnqueuePassengerAdd(player, VehicleSeatType.Pilot, 0);
            mount.AddToMap(player.Map, player.Position);

            // matches the same "also cast" hack SpellEffectHandler.HandleEffectSummonMount relies on for
            // every mount summon in the game - without these the player has no riding skill/speed
            player.CastSpell(RidingLicenseSpellId, spellParametersFactory.Resolve());
            player.CastSpell(MountSprintSpellId, spellParametersFactory.Resolve());
        }

        private static void RemoveBarrier(IPlayer player)
        {
            foreach (IWorldEntity barrier in player.GetVisibleCreature<IWorldEntity>(BarrierCreatureId))
                barrier.RemoveFromMap();
        }

        /// <summary>
        /// Grant the faction-appropriate hoverboard tutorial quest if the player doesn't already have it,
        /// since this tutorial section has no in-world quest giver to accept it from.
        /// </summary>
        internal static void EnsureTutorialQuestActive(IPlayer player, IGlobalQuestManager globalQuestManager)
        {
            ushort questId = player.Faction1 == Faction.Dominion ? DominionQuestId : ExileQuestId;
            if (player.QuestManager.GetQuestState(questId) != null)
                return;

            IQuestInfo info = globalQuestManager.GetQuestInfo(questId);
            if (info == null)
                return;

            player.QuestManager.QuestAdd(info);
        }

        /// <summary>
        /// Progress the single objective in <see cref="ObjectiveChain"/> at the given index for the player's
        /// faction quest variant, auto-completing the quest once every objective is done since it has no
        /// in-world receiver creature to hand it in to.
        /// </summary>
        internal static void CompleteObjective(IPlayer player, IGlobalQuestManager globalQuestManager, int chainIndex)
        {
            EnsureTutorialQuestActive(player, globalQuestManager);

            ushort questId = player.Faction1 == Faction.Dominion ? DominionQuestId : ExileQuestId;

            if (chainIndex >= 0 && chainIndex < ObjectiveChain.Length)
            {
                uint objectiveId = player.Faction1 == Faction.Dominion
                    ? ObjectiveChain[chainIndex].Dominion
                    : ObjectiveChain[chainIndex].Exile;

                player.QuestManager.ObjectiveUpdate(objectiveId, 1u);
            }

            if (player.QuestManager.GetQuestState(questId) == QuestState.Achieved)
                player.QuestManager.QuestCompleteAuto(questId);
        }
    }
}
