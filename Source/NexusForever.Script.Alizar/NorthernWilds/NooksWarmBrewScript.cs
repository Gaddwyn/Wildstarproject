using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// "Nooks' Warm Brew" (creature 51019, "Northern Wilds - 1 - Q8961 Flavor Buff"), the pot that Nooks Barkbiter leaves by the fire of the wreckage once "Wreckage Refuge" (8961) is done: drinking it
    /// (a 5 second cast, "Drinking Brew") gives the buff "Feeling Warm" (50277), "You now run slightly faster, thanks to the brew Nooks placed by the wreckage fire", for 5 minutes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (from the video of the quests of the zone by CutenessDoom, "#6 Wreckage Refuge, Talk to Nooks Barkbiter, Unlocks Nook's Warm Brew object", where the narrator says that the quest
    /// unlocks the brew, "a run speed bonus", and from the client data): the creature only has the generic activation spell 1817 and an animation state prerequisite (20943: the quest 8961 completed
    /// and the player not under the buff 50277), which the client uses to show the pot; nothing in the data applies the buff, so it is done here when the activation succeeds.
    /// </para>
    /// <para>
    /// TODO: not compared to retail. The buff is only given to a player that completed the quest (the client does not offer the activation to the others, this is for a client that does).
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(51019)]
    public class NooksWarmBrewEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // "Wreckage Refuge"
        private const ushort QuestId = 8961;

        // "Feeling Warm"
        private const uint BuffSpell4Id = 50277u;

        private readonly IFactory<ISpellParameters> spellParametersFactory;

        public NooksWarmBrewEntityScript(
            IFactory<ISpellParameters> spellParametersFactory)
        {
            this.spellParametersFactory = spellParametersFactory;
        }

        public void OnLoad(IWorldEntity owner)
        {
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            if (activator.QuestManager.GetQuestState(QuestId) != QuestState.Completed)
                return;

            ISpell active = activator.GetSpellBySpellId(BuffSpell4Id);
            active?.Finish();

            ISpellParameters parameters = spellParametersFactory.Resolve();
            parameters.PrimaryTargetId        = activator.Guid;
            parameters.UserInitiatedSpellCast = false;
            activator.CastSpell(BuffSpell4Id, parameters);
        }
    }
}
