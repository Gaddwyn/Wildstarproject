using System.Linq;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "Residual Anomaly Effect" (14014, "Q3884 - Residual Anomaly Effect - Green - Northern Wilds - Scientist Sub-Mission"), the green residue on the ground that the Spatial Anomaly (12535) of
    /// "Spatial Anomaly" (4526) leaves along its way: walking through it gives the jump boost that the climb to the Eldan statue needs.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (from the video of the quests of the zone by CutenessDoom, "#17 Spatial Anomaly", the narrator says that you walk through the green residue that the anomaly leaves, that it
    /// boosts your jump for a while and that you use it to follow the anomaly on the platforms up to the Eldan statue, and from the client data): the creature has no spell of its own (a Simple creature
    /// with a model), the jump boost is "Gravitational Damping - Q3884" (25466: jump height x10, falling damage x0.1, for 16 seconds, with a signal for the client's scripts) and the texts of the alerts
    /// of the video are LocalizedText 123231 "The anomaly has left a residual energy surge on the ground. Walk through it to gain new powers!" and 123232 "Energy surges through you, enabling you to jump
    /// to great heights. Jump to continue following the anomaly!".
    /// </para>
    /// <para>
    /// TODO: not compared to retail. The sniff has no residue (nor any anomaly but the one at the wreckage), so where it is and when it shows are guesses: <see cref="SpatialAnomalyEntityScript"/> puts
    /// one along the way of the anomaly every few units, and the player sees them from the moment that the first objective of the quest is done until the quest is achieved. The alerts of the video are
    /// not sent (nothing in the server shows a text like that; the signal of the spell may show it on the client).
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(14014)]
    public class AnomalyResidueEntityScript : ICanSeeMeScript, IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // "Spatial Anomaly" and its first objective, "Investigate ship wreckage"
        private const ushort QuestId = 4526;
        private const uint InvestigateObjectiveId = 6164u;

        // "Gravitational Damping - Q3884", 16 seconds
        private const uint JumpBoostSpell4Id = 25466u;

        // the distance from the residue at which the player walks through it (the residue is a patch of the ground of a few units)
        private const float TriggerRange = 4f;

        private readonly IFactory<ISpellParameters> spellParametersFactory;

        public AnomalyResidueEntityScript(
            IFactory<ISpellParameters> spellParametersFactory)
        {
            this.spellParametersFactory = spellParametersFactory;
        }

        public void OnLoad(IWorldEntity owner)
        {
            owner.SetInRangeCheck(TriggerRange);
        }

        /// <summary>
        /// Determines whether the specified <see cref="IGridEntity"/> can see this entity.
        /// </summary>
        public bool CanSeeMe(IGridEntity gridEntity)
        {
            return gridEntity is not IPlayer player || IsFollowingAnomaly(player);
        }

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is added to range check range.
        /// </summary>
        public void OnEnterRange(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player || !IsFollowingAnomaly(player))
                return;

            // walking through another patch gives the 16 seconds again
            ISpell active = player.GetSpellBySpellId(JumpBoostSpell4Id);
            active?.Finish();

            ISpellParameters parameters = spellParametersFactory.Resolve();
            parameters.PrimaryTargetId        = player.Guid;
            parameters.UserInitiatedSpellCast = false;
            player.CastSpell(JumpBoostSpell4Id, parameters);
        }

        /// <summary>
        /// Return if the player is on "Spatial Anomaly" with the wreckage investigated and the anomaly not caught yet.
        /// </summary>
        private static bool IsFollowingAnomaly(IPlayer player)
        {
            IQuest quest = player.QuestManager.GetActiveQuest(QuestId);
            if (quest == null || quest.State != QuestState.Accepted)
                return false;

            IQuestObjective investigate = quest.SingleOrDefault(o => o.ObjectiveInfo.Entry.Id == InvestigateObjectiveId);
            return investigate != null && investigate.IsComplete();
        }
    }
}
