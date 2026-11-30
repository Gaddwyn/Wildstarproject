using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Completes the objective of quest 8784 "Everything You Ever Wanted to Know" ("Listen to Elderoot's knowledge", objective 15740) when
    /// the player interacts with Elderoot, or simply walks up to him, and plays the cinematic in which the Dominion destroys him.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The objective is a QuestObjectiveType.ActivateEntity with Data = 0, so the generic by-creature-id dispatch never completes it. It
    /// used to be completed by a quest script on accept, which never ran: a quest sets its state before its scripts are created.
    /// </para>
    /// <para>
    /// The cinematic is <see cref="IElderootBurns"/>, a reconstruction from the client data (see its remarks for what is guessed).
    /// In retail it is played from Elderoot's holographic head (creature 72021, Quest2 8784 / 7540 objective location). Walking within 4
    /// units does the same as clicking, in case the client does not offer the interaction on the hologram (same workaround as Queen
    /// Myala's).
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(72021, 36247)]
    public class ElderootKnowledgeEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private const ushort QuestId = 8784;
        private const uint ListenObjectiveId = 15740;
        private const float ListenRange = 4f;

        // a player that was sent the cinematic, with when: the quest only moves on when it is over, so the player must not be sent it again meanwhile
        private static readonly TimeSpan CinematicLength = TimeSpan.FromSeconds(60d);

        private readonly ICinematicFactory cinematicFactory;
        private static readonly Dictionary<uint, DateTime> watching = [];

        private IWorldEntity entity;

        public ElderootKnowledgeEntityScript(
            ICinematicFactory cinematicFactory)
        {
            this.cinematicFactory = cinematicFactory;
        }

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
            entity.SetInRangeCheck(ListenRange);
        }

        public void OnInteract(IPlayer interactor)
        {
            Listen(interactor);
        }

        public void OnEnterRange(IGridEntity gridEntity)
        {
            if (gridEntity is IPlayer player)
                Listen(player);
        }

        private void Listen(IPlayer player)
        {
            IQuest quest = player.QuestManager.GetActiveQuest(QuestId);
            if (quest == null || quest.State != QuestState.Accepted)
                return;

            if (watching.TryGetValue(player.Guid, out DateTime started) && DateTime.UtcNow - started < CinematicLength)
                return;

            watching[player.Guid] = DateTime.UtcNow;

            // the objective is completed once the cinematic is over: completing it moves the quest to Achieved, which hides Elderoot's head
            // (its visibility is limited to the quests in progress) and shows the fires, in the middle of the cinematic
            ICinematicBase cinematic = cinematicFactory.CreateCinematic<IElderootBurns>();
            cinematic.OnEnded = p =>
            {
                watching.Remove(p.Guid);

                IQuest active = p.QuestManager.GetActiveQuest(QuestId);
                if (active != null && active.State == QuestState.Accepted)
                    p.QuestManager.ObjectiveUpdate(ListenObjectiveId, 1u);
            };

            player.CinematicManager.QueueCinematic(cinematic);
        }
    }
}
