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
    /// The "Espernetic Interface" (creature 28080, the Eldan teleporter on the platform of the Elderoot Refuge): accessing it is the objective 9675 of quest 6302
    /// "Waking Elderoot", and wakes Elderoot up in the cinematic <see cref="IElderootAwakens"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The objective is completed once the cinematic is over, not when it starts: that moves the quest on to Achieved (the hidden objective is completed by
    /// <see cref="WakingElderootQuestScript"/>), which shows the player the awake tree (<see cref="ElderootPropEntityScript"/>), and the player's own state of
    /// the tree must not change in the middle of the cinematic.
    /// </para>
    /// <para>
    /// The interface's activation spell (Spell4IdActivate00 1817, 2s) has never been seen to send a ClientActivateUnit packet (see
    /// <see cref="WakingElderootQuestScript"/>), so the quest could not be played. Like Elderoot's holographic head (<see cref="ElderootKnowledgeEntityScript"/>),
    /// walking up to the interface does the same as clicking it.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(28080)]
    public class EsperneticInterfaceEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private const ushort QuestId = 6302;
        private const byte AccessInterfaceObjectiveIndex = 0;
        private const uint AccessInterfaceObjectiveId = 9675;
        private const float AccessRange = 5f;

        // a player that was sent the cinematic, with when: the quest only moves on when it is over, so the player must not be sent it again meanwhile
        private static readonly TimeSpan CinematicLength = TimeSpan.FromSeconds(40d);

        private static readonly Dictionary<uint, DateTime> watching = [];

        private readonly ICinematicFactory cinematicFactory;

        private IWorldEntity entity;

        public EsperneticInterfaceEntityScript(
            ICinematicFactory cinematicFactory)
        {
            this.cinematicFactory = cinematicFactory;
        }

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
            entity.SetInRangeCheck(AccessRange);
        }

        public void OnInteract(IPlayer interactor)
        {
            Access(interactor);
        }

        public void OnActivate(IPlayer activator)
        {
            Access(activator);
        }

        public void OnEnterRange(IGridEntity gridEntity)
        {
            if (gridEntity is IPlayer player)
                Access(player);
        }

        private void Access(IPlayer player)
        {
            IQuest quest = player.QuestManager.GetActiveQuest(QuestId);
            if (quest == null || quest.State != QuestState.Accepted || IsAccessObjectiveComplete(quest))
                return;

            if (watching.TryGetValue(player.Guid, out DateTime started) && DateTime.UtcNow - started < CinematicLength)
                return;

            watching[player.Guid] = DateTime.UtcNow;

            ICinematicBase cinematic = cinematicFactory.CreateCinematic<IElderootAwakens>();
            cinematic.OnEnded = p =>
            {
                watching.Remove(p.Guid);

                IQuest active = p.QuestManager.GetActiveQuest(QuestId);
                if (active != null && active.State == QuestState.Accepted && !IsAccessObjectiveComplete(active))
                    p.QuestManager.ObjectiveUpdate(AccessInterfaceObjectiveId, 1u);
            };

            player.CinematicManager.QueueCinematic(cinematic);
        }

        private static bool IsAccessObjectiveComplete(IQuest quest)
        {
            return quest.FirstOrDefault(o => o.Index == AccessInterfaceObjectiveIndex)?.IsComplete() == true;
        }
    }
}
