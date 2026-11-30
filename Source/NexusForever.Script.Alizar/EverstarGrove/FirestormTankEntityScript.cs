using System.Numerics;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map.Search;
using NexusForever.Game.Abstract.PublicEvent;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.GameTable;
using NexusForever.Script.Template.AI;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;
using NexusForever.Shared.Game;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// The Firestorm Tank (27575) of Fort Firestorm: the target of the world event 252 "Firestorm's Fury", whose only objective is "Destroy the Firestorm Tank"
    /// (<see cref="PublicEventObjectiveType.KillEventObjectiveUnit"/>, count 1, at the position of the tank). It is also the target of the challenge 1020
    /// ("IMBUEMENT: Dominion Tank Police", target group 3736).
    /// </summary>
    /// <remarks>
    /// The client data holds the event, its objective and its text, but nothing that starts it: the tank is an ordinary creature placed in the world (the sniff has it at the position of the
    /// objective). The event is created when a player comes close to the tank, the players near it take part, and the death of the tank completes the objective. The join and leave distances
    /// are guesses (the event has no area in the data besides the position of the objective and the zone 1420). The rewards of the event (the reward tier of the end message) are not given.
    /// </remarks>
    [ScriptFilterCreatureId(27575)]
    public class FirestormTankEntityScript : CombatAI, ISearchCheck<IPlayer>
    {
        private const uint PublicEventId = 252;

        /// <summary>
        /// World the event belongs to (the Eastern continent), the manager of any other map refuses to create it.
        /// </summary>
        private const uint WorldId = 990;

        /// <summary>
        /// Distance from the tank at which a player takes part in the event.
        /// </summary>
        private const float JoinRange = 70f;

        /// <summary>
        /// Distance from the tank at which a player who takes part in the event leaves it.
        /// </summary>
        private const float LeaveRange = 100f;

        private readonly UpdateTimer eventTimer = new(TimeSpan.FromSeconds(1));

        public FirestormTankEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            IGameTableManager gameTableManager,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager,
            IAssetManager assetManager)
            : base(spellParametersFactory, gameTableManager, eventFactory, eventManager, assetManager)
        {
        }

        public bool CheckEntity(IPlayer player)
        {
            return Vector3.Distance(entity.Position, player.Position) < JoinRange;
        }

        public override void Update(double lastTick)
        {
            base.Update(lastTick);

            if (entity.Map == null || entity.Map.Entry.Id != WorldId || !entity.IsAlive)
                return;

            eventTimer.Update(lastTick);
            if (!eventTimer.HasElapsed)
                return;

            eventTimer.Reset();
            UpdateParticipants();
        }

        private void UpdateParticipants()
        {
            IPublicEventManager manager = entity.Map.PublicEventManager;
            IPublicEvent publicEvent = manager.GetEvent(PublicEventId);

            // a finished event is removed by the manager on its next update, the next one is created then
            if (publicEvent is { HasFinished: true })
                return;

            List<IPlayer> nearby = entity.Map.Search(entity.Position, JoinRange, this)
                .Where(p => p.IsAlive && p.Faction1 != entity.Faction1)
                .ToList();

            // the event is created when someone is close, it ends when the last participant leaves
            if (publicEvent == null)
            {
                if (nearby.Count == 0)
                    return;

                publicEvent = manager.CreateEvent(PublicEventId);
                if (publicEvent == null)
                    return;
            }

            var members = new Dictionary<ulong, IPlayer>();
            foreach (IPublicEventTeamMember member in publicEvent.GetTeams().SelectMany(t => t.GetMembers()))
            {
                IPlayer memberPlayer = member.GetPlayer();
                if (memberPlayer != null)
                    members[member.CharacterId] = memberPlayer;
            }

            // leave first: the last one to leave ends the event
            foreach (IPlayer member in members.Values)
            {
                if (member.Map != entity.Map || Vector3.Distance(entity.Position, member.Position) > LeaveRange)
                    publicEvent.LeaveEvent(member, PublicEventRemoveReason.LeftArea);
            }

            if (publicEvent.HasFinished)
                return;

            foreach (IPlayer player in nearby)
            {
                if (!members.ContainsKey(player.CharacterId))
                    publicEvent.JoinEvent(player, PublicEventTeam.PublicTeam);
            }
        }

        /// <summary>
        /// Invoked when <see cref="IUnitEntity"/> is killed.
        /// </summary>
        public override void OnDeath()
        {
            base.OnDeath();

            if (entity.Map.Entry.Id != WorldId)
                return;

            entity.Map.PublicEventManager.UpdateObjective(PublicEventObjectiveType.KillEventObjectiveUnit, 0, 1);
        }
    }
}
