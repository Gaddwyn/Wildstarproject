using System.Linq;
using System.Numerics;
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
    /// Attached to quest 4526 "Spatial Anomaly". Its two objectives have no creature and no target group (ActivateEntity with no data), only a marker each in the client data:
    /// "Investigate ship wreckage" (6164, WorldLocation2 9706, 1 unit around (4536, -716, -5801)) and "Follow the Spatial Anomaly and attempt to catch it" (6165, WorldLocation2 40764,
    /// 40 units around (4560, -711, -5803)).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The first one is completed when the player is next to the wreckage. The second one when the player, having done the first, gets to where the anomaly ends up
    /// (<see cref="SpatialAnomalyEntityScript"/>: the end of its spline 3377, 47 units over the wreckage and out of reach on foot, so this is the horizontal distance). Both distances are guesses,
    /// the data has no trigger for them.
    /// </para>
    /// <para>
    /// Once the anomaly is caught (the quest is achieved) and when the quest is handed in, the player gets "Northern Wilds - Q4526" (79423: no falling damage and a slower fall for 10 seconds): the video
    /// of the quests of the zone says "answer your datachron to complete the quest and do not hesitate to jump straight down, the anomaly gives you a bonus that cancels the falling damage for a while".
    /// </para>
    /// </remarks>
    [ScriptFilterOwnerId(4526)]
    public class SpatialAnomalyQuestScript : IQuestScript, IOwnedScript<IQuest>
    {
        private const uint InvestigateObjectiveId = 6164u;
        private const uint FollowObjectiveId      = 6165u;

        private static readonly Vector3 Wreckage    = new(4536.17f, -715.84f, -5801.43f);
        private static readonly Vector3 AnomalyEnd  = new(4577.4f, -670.0f, -5778.1f);

        private const float WreckageRange = 8f;
        private const float AnomalyRange  = 12f;

        // "Northern Wilds - Q4526"
        private const uint FallProtectionSpell4Id = 79423u;

        private readonly IFactory<ISpellParameters> spellParametersFactory;

        private IQuest owner;

        public SpatialAnomalyQuestScript(
            IFactory<ISpellParameters> spellParametersFactory)
        {
            this.spellParametersFactory = spellParametersFactory;
        }

        public void OnLoad(IQuest owner)
        {
            this.owner = owner;
        }

        public void Update(double lastTick)
        {
            IQuestObjective investigate = owner.SingleOrDefault(o => o.ObjectiveInfo.Entry.Id == InvestigateObjectiveId);
            IQuestObjective follow      = owner.SingleOrDefault(o => o.ObjectiveInfo.Entry.Id == FollowObjectiveId);
            if (investigate == null || follow == null)
                return;

            IPlayer player = owner.Player;
            if (!investigate.IsComplete())
            {
                if (Distance(player.Position, Wreckage) <= WreckageRange && Math.Abs(player.Position.Y - Wreckage.Y) <= 10f)
                    player.QuestManager.ObjectiveUpdate(InvestigateObjectiveId, 1u);

                return;
            }

            if (!follow.IsComplete() && Distance(player.Position, AnomalyEnd) <= AnomalyRange)
                player.QuestManager.ObjectiveUpdate(FollowObjectiveId, 1u);
        }

        public void OnQuestStateChange(QuestState newState, QuestState oldState)
        {
            if (newState is not (QuestState.Achieved or QuestState.Completed))
                return;

            // the player is at the top of a cliff and about to jump down
            IPlayer player = owner.Player;
            ISpell active = player.GetSpellBySpellId(FallProtectionSpell4Id);
            active?.Finish();

            ISpellParameters parameters = spellParametersFactory.Resolve();
            parameters.PrimaryTargetId        = player.Guid;
            parameters.UserInitiatedSpellCast = false;
            player.CastSpell(FallProtectionSpell4Id, parameters);
        }

        private static float Distance(Vector3 a, Vector3 b)
        {
            return new Vector2(a.X - b.X, a.Z - b.Z).Length();
        }
    }
}
