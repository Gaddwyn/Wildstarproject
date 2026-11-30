using System.Linq;
using System.Numerics;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Spell;
using NexusForever.GameTable;
using NexusForever.Script.Template;
using NexusForever.Script.Template.AI;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;
using NexusForever.Shared.Game;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "Dominion Ultrabot" (12526, "Northern Wilds - 1 - Q3487 - Quest Target - PathScientist Scan - Warbot") of Camp Icefury: it hides in the forest and comes out to fight when a player gets
    /// in front of it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (from the player of the test, who remembers the retail game: "ce robot est censé être caché dans la forêt et en sortir quand le joueur se trouve devant pour l'affrontement"):
    /// the sniff has the ultrabot at (4387.6, -699.2, -5131.2), at the edge of the trees of the camp, and the client data has nothing about the way it hides or comes out (no spell, no state, the
    /// creature is a plain Warbot with the Dominion faction), so everything below is a guess.
    /// </para>
    /// <para>
    /// TODO: not compared to retail. The ultrabot is hidden (nobody sees it, it does not fight and the players do not even get its entity) until a player walks to <see cref="EmergeRange"/> units of it
    /// in front of it (<see cref="EmergeFrontArc"/>); it then appears and, <see cref="EmergeTime"/> later, attacks that player (if they are not far over its level, as for the aggro on sight of the
    /// generic combat AI). It hides again when it has been out of combat and at home, with no player near, for <see cref="HideDelay"/>, and every time that it respawns. How it comes out (the client
    /// shows the entity: there is no animation of the robot standing up or walking out of the trees) is not known.
    /// </para>
    /// <para>
    /// Otherwise it is the generic combat AI of ordinary creatures (it idle-wanders around its spawn point) and the achievement "Warbot Wrangler" (1296) for each player of the threat list when it dies, as
    /// <see cref="NorthernWildsKillAchievementEntityScript"/> does for the other creatures of the zone.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(12526)]
    public class DominionUltrabotEntityScript : CombatAI, INoAggroScript, ICanSeeMeScript, IUnitScript
    {
        // "Warbot Wrangler"
        private const ushort AchievementId = 1296;

        // a player this close, and not behind, wakes it up
        private const float EmergeRange    = 16f;
        private const float EmergeFrontArc = MathF.PI * 5f / 6f;

        // the time between the robot showing up and its attack
        private static readonly TimeSpan EmergeTime = TimeSpan.FromSeconds(2d);

        // out of combat, at home and with nobody this near for this long: back into the forest
        private static readonly TimeSpan HideDelay = TimeSpan.FromSeconds(30d);
        private const float HideRange = 45f;
        private const float HomeRange = 6f;

        // a player that many levels over the robot is not attacked on sight (the rule of the generic combat AI)
        private const int NoAttackLevelDifference = 10;

        private static readonly TimeSpan ScanInterval = TimeSpan.FromSeconds(0.25d);

        private readonly Dictionary<uint, IPlayer> players = [];
        private readonly UpdateTimer scanTimer = new(ScanInterval);
        private UpdateTimer emergeTimer;
        private uint emergeTarget;
        private double idleTime;

        private bool dormant = true;
        private bool emerging;

        protected override bool CanWander => true;

        /// <summary>
        /// Whether <see cref="CombatAI"/> must ignore every aggro attempt: not while it hides, nor while it comes out.
        /// </summary>
        public bool AggroDisabled => dormant || emerging;

        public DominionUltrabotEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            IGameTableManager gameTableManager,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager,
            IAssetManager assetManager)
            : base(spellParametersFactory, gameTableManager, eventFactory, eventManager, assetManager)
        {
        }

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is added to <see cref="IBaseMap"/> (when the world loads and every time that the robot respawns): it is in the forest.
        /// </summary>
        public override void OnAddToMap(IBaseMap map)
        {
            base.OnAddToMap(map);

            dormant     = true;
            emerging    = false;
            emergeTimer = null;
            idleTime    = 0d;
        }

        /// <summary>
        /// Determines whether the specified <see cref="IGridEntity"/> can see this entity.
        /// </summary>
        public bool CanSeeMe(IGridEntity gridEntity)
        {
            return !dormant || gridEntity is not IPlayer;
        }

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is added to vision range: the players that the robot can see (it does see them when they can not see it) are the ones that can wake it up.
        /// </summary>
        public void OnAddVisibleEntity(IGridEntity visible)
        {
            if (visible is IPlayer player)
                players[player.Guid] = player;
        }

        public override void Update(double lastTick)
        {
            base.Update(lastTick);

            if (!entity.IsAlive)
                return;

            if (emerging)
            {
                emergeTimer.Update(lastTick);
                if (emergeTimer.HasElapsed)
                    FinishEmerging();

                return;
            }

            scanTimer.Update(lastTick);
            if (!scanTimer.HasElapsed)
                return;

            scanTimer.Reset();

            foreach (uint guid in players.Keys.ToList())
            {
                if (entity.GetVisible<IPlayer>(guid) == null)
                    players.Remove(guid);
            }

            if (dormant)
            {
                IPlayer player = players.Values.FirstOrDefault(CanWakeUp);
                if (player != null)
                    Emerge(player);

                return;
            }

            // nothing to hide from yet: it is fighting, away from home or someone is near
            if (entity.InCombat
                || Vector3.Distance(entity.Position, entity.LeashPosition) > HomeRange
                || players.Values.Any(p => Vector3.Distance(entity.Position, p.Position) <= HideRange))
            {
                idleTime = 0d;
                return;
            }

            idleTime += ScanInterval.TotalSeconds;
            if (idleTime >= HideDelay.TotalSeconds)
            {
                dormant  = true;
                idleTime = 0d;
                RefreshPlayersVisibility();
            }
        }

        public void OnKillReward(IPlayer player)
        {
            if (!player.AchievementManager.HasCompletedAchievement(AchievementId))
                player.AchievementManager.GrantAchievement(AchievementId);
        }

        private bool CanWakeUp(IPlayer player)
        {
            return player.IsAlive
                && Vector3.Distance(entity.Position, player.Position) <= EmergeRange
                && IsInFront(player);
        }

        /// <summary>
        /// Returns whether the supplied player is in front of the robot (not behind it).
        /// </summary>
        /// <remarks>
        /// The same convention as <see cref="CombatAI"/>: the yaw is the X rotation, offset by a quarter turn.
        /// </remarks>
        private bool IsInFront(IPlayer player)
        {
            float facing   = -entity.Rotation.X - MathF.PI / 2f;
            float toTarget = MathF.Atan2(player.Position.Z - entity.Position.Z, player.Position.X - entity.Position.X);

            float difference = MathF.Abs(toTarget - facing) % (MathF.PI * 2f);
            if (difference > MathF.PI)
                difference = MathF.PI * 2f - difference;

            return difference <= EmergeFrontArc;
        }

        /// <summary>
        /// The robot shows up for the players that see it: it attacks <paramref name="player"/> when <see cref="EmergeTime"/> is over.
        /// </summary>
        private void Emerge(IPlayer player)
        {
            dormant     = false;
            emerging    = true;
            emergeTarget = player.Guid;
            emergeTimer = new UpdateTimer(EmergeTime);
            idleTime    = 0d;

            RefreshPlayersVisibility();
        }

        private void FinishEmerging()
        {
            emerging    = false;
            emergeTimer = null;

            if (!players.TryGetValue(emergeTarget, out IPlayer player) || !player.IsAlive)
                return;

            if ((int)player.Level - (int)entity.Level >= NoAttackLevelDifference)
                return;

            AggroEntity(player);
        }

        /// <summary>
        /// Make the players that the robot sees evaluate again what they see of it (it shows up, or it is hidden).
        /// </summary>
        private void RefreshPlayersVisibility()
        {
            foreach (IPlayer player in players.Values.ToList())
                player.VisibilityUpdate();
        }
    }
}
