using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Reputation;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the Combat Hologram Projector prop (creature 73735) that
    /// bridges the hoverboard tutorial into the combat training section. Completes the final objective of
    /// <see cref="HoverboardActivateEntityScript.ObjectiveChain"/> (index 4, "activate the combat hologram"),
    /// which finishes and rewards the hoverboard tutorial quest, using the real `OnActivate` hook fired by
    /// the client's interact/right-click action. Also grants "The Face of the Enemy" (10518 Exile / 10524
    /// Dominion) - the real client quest matching this combat training area (kill/detonate/interrupt
    /// objectives referencing the exact creatures placed here) - since it has no in-world giver either.
    /// </summary>
    /// <remarks>
    /// The destination is faction-specific: Exile players go to the "Virtual Battle Beast" cluster (creature
    /// 73464, near the Target Dummy - Practice Fighting entities), Dominion players go to the "Warfare Woods"
    /// cluster (creature 73465, "Virtual Defense Dagun") - confirmed via real client footage showing the
    /// Dominion NPE combat training area named "Warfare Woods (Sanctuary)" fighting Virtual Defense Dagun,
    /// which matches creature 73465's real name and placement coordinates (previously mislabeled "coordinates
    /// are for testing only" in the SQL, but are the genuine Dominion-side placement). The quest's kill
    /// objectives (KillCreature) progress automatically through the existing generic kill-credit system, no
    /// extra scripting needed there. Completion is handled by <see cref="CombatTrainingCompleteQuestScript"/>.
    /// </remarks>
    [ScriptFilterScriptName("CombatHologramActivateEntityScript")]
    public class CombatHologramActivateEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // "The Face of the Enemy", Exile variant
        private const ushort ExileQuestId    = 10518;
        // "The Face of the Enemy", Dominion variant
        private const ushort DominionQuestId = 10524;

        private const ushort WorldId = 3460;

        // near the Virtual Battle Beast cluster (creature 73464) / Target Dummy - Practice Fighting entities
        private const float ExileDestinationX = -178f;
        private const float ExileDestinationY = -879.9f;
        private const float ExileDestinationZ = 264f;

        // near the Virtual Defense Dagun cluster (creature 73465), "Warfare Woods" area
        private const float DominionDestinationX = 47.6f;
        private const float DominionDestinationY = -875f;
        private const float DominionDestinationZ = 293f;

        private readonly IGlobalQuestManager globalQuestManager;
        private readonly ICinematicFactory cinematicFactory;

        public CombatHologramActivateEntityScript(IGlobalQuestManager globalQuestManager, ICinematicFactory cinematicFactory)
        {
            this.globalQuestManager = globalQuestManager;
            this.cinematicFactory   = cinematicFactory;
        }

        public void OnActivate(IPlayer activator)
        {
            Continue(activator);
        }

        public void OnActivateCast(IPlayer activator)
        {
            Continue(activator);
        }

        private void Continue(IPlayer activator)
        {
            HoverboardActivateEntityScript.CompleteObjective(activator, globalQuestManager, 4);
            EnsureCombatTrainingQuestActive(activator);

            bool dominion = activator.Faction1 == Faction.Dominion;

            // teleports first, then queues the cinematic once loading is confirmed complete - see the remarks
            // on HousingHologramProjectorActivateEntityScript for why (queueing immediately after TeleportTo
            // races the client's own loading screen and cuts playback short)
            activator.TeleportTo(WorldId,
                dominion ? DominionDestinationX : ExileDestinationX,
                dominion ? DominionDestinationY : ExileDestinationY,
                dominion ? DominionDestinationZ : ExileDestinationZ);
            activator.EnteredWorldCallback = () =>
                activator.CinematicManager.QueueCinematic(cinematicFactory.CreateCinematic<INoviceTutorialCombatProjector>());
        }

        private void EnsureCombatTrainingQuestActive(IPlayer player)
        {
            ushort questId = player.Faction1 == Faction.Dominion ? DominionQuestId : ExileQuestId;
            if (player.QuestManager.GetQuestState(questId) != null)
                return;

            IQuestInfo info = globalQuestManager.GetQuestInfo(questId);
            if (info == null)
                return;

            player.QuestManager.QuestAdd(info);
        }
    }
}
