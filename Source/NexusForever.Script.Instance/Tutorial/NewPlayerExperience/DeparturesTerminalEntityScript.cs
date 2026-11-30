using NexusForever.Game.Abstract.Character;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.Reputation;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached by name (via `entity_script`) to the four Departures Terminal props - Exile: creatures 73605
    /// "Everstar Grove" and 73606 "The Northern Wilds"; Dominion: creatures 74772 "Crimson Isle" and 74773
    /// "Levian Bay" - that end "Bon Voyage" (quest 10528 Exile / 10530 Dominion) and exit the tutorial.
    /// </summary>
    /// <remarks>
    /// TODO: both terminals of a given faction lead to the same place - the player's normal race/faction
    /// starting location (<see cref="CharacterCreationStart.Nexus"/>, the same lookup used by character
    /// creation), since the terminal choice only appears to be narrative flavour, not an actual different
    /// destination per option.
    /// </remarks>
    [ScriptFilterScriptName("DeparturesTerminalEntityScript")]
    public class DeparturesTerminalEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // "Bon Voyage" objectives, Exile (quest 10528): umbrella "Travel to Nexus" + the two
        // narrative-flavour path choices
        private const uint ExileTravelObjectiveId        = 21327;
        private const uint ExileTravelViaNorthernWildsId = 21328;
        private const uint ExileTravelViaEverstarGroveId = 21329;
        private const ushort ExileBonVoyageQuestId       = 10528;

        // "Bon Voyage" objectives, Dominion (quest 10530): same structure, Levian Bay / Crimson Isle
        private const uint DominionTravelObjectiveId       = 21348;
        private const uint DominionTravelViaLevianBayId     = 21349;
        private const uint DominionTravelViaCrimsonIsleId   = 21350;
        private const ushort DominionBonVoyageQuestId      = 10530;

        private readonly ICharacterManager characterManager;
        private readonly ICinematicFactory cinematicFactory;

        public DeparturesTerminalEntityScript(ICharacterManager characterManager, ICinematicFactory cinematicFactory)
        {
            this.characterManager = characterManager;
            this.cinematicFactory = cinematicFactory;
        }

        public void OnActivate(IPlayer activator)
        {
            Depart(activator);
        }

        public void OnActivateCast(IPlayer activator)
        {
            Depart(activator);
        }

        private void Depart(IPlayer activator)
        {
            bool dominion = activator.Faction1 == Faction.Dominion;

            uint travelObjectiveId = dominion ? DominionTravelObjectiveId : ExileTravelObjectiveId;
            uint travelViaAId      = dominion ? DominionTravelViaLevianBayId : ExileTravelViaNorthernWildsId;
            uint travelViaBId      = dominion ? DominionTravelViaCrimsonIsleId : ExileTravelViaEverstarGroveId;
            ushort bonVoyageQuestId = dominion ? DominionBonVoyageQuestId : ExileBonVoyageQuestId;

            activator.QuestManager.ObjectiveUpdate(travelObjectiveId, 1u);
            activator.QuestManager.ObjectiveUpdate(travelViaAId, 1u);
            activator.QuestManager.ObjectiveUpdate(travelViaBId, 1u);

            if (activator.QuestManager.GetQuestState(bonVoyageQuestId) == QuestState.Achieved)
                activator.QuestManager.QuestCompleteAuto(bonVoyageQuestId);

            // no confirmed Exile equivalent text was found for this radio-chatter cinematic - see the
            // remarks on NoviceTutorialDeparture
            if (dominion)
                activator.CinematicManager.QueueCinematic(cinematicFactory.CreateCinematic<INoviceTutorialDeparture>());

            ILocation startingLocation = characterManager.GetStartingLocation(activator.Race, activator.Faction1, CharacterCreationStart.Nexus);
            if (startingLocation != null)
                activator.TeleportTo(startingLocation.World, startingLocation.Position);
        }
    }
}
