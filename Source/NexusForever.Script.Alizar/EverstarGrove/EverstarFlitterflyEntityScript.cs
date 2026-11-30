using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// The "Everstar Flitterfly" (28977), the yellow butterfly-like insects that float over the Everstar Grove (129 of them in the sniff: Mystwood Forest, around the Elderoot Refuge
    /// and inside the Blighted Tunnel, a median of 2 over the ground and up to 6): a player catches one by running or jumping through it. Found with a video of the challenge
    /// "Flitterfly Chaser" (410) by CutenessDoom: catching one starts the challenge (6 of them in 5 minutes), gives the buff "Float Like a Flitterfly" (+30% movement speed, 20 seconds), and
    /// 6 of them give the achievement "Flitter Flyin'" (3505, "You smacked 6 flitterflies", with or without the challenge); the flitterflies do not move.
    /// </summary>
    /// <remarks>
    /// The client data links none of it to the creature (no activation spell, no flag): that a catch is a proximity (a distance of a jump, 3.5 units) and that the flitterfly comes back
    /// after 5 minutes for the player that caught it (it is only hidden for that player, like the discoveries) are guesses. The distance is measured in three dimensions, the range check of
    /// the creature only knows the horizontal one.
    /// </remarks>
    [ScriptFilterCreatureId(28977)]
    public class EverstarFlitterflyEntityScript : INonPlayerScript, IOwnedScript<ICreatureEntity>
    {
        // "Everstar Grove - CH410 - Butterfly Buff": the UnitPropertyModifier of +30% movement speed for 20 seconds
        private const uint ButterflyBuffSpell4Id = 50157u;

        // "Flitterfly Chaser", and the achievement of the 6 flitterflies
        private const uint FlitterflyChaserChallengeId = 410u;
        private const ushort FlitterFlyinAchievementId = 3505;

        /// <summary>
        /// Distance, in three dimensions, within which a player catches the flitterfly.
        /// </summary>
        private const float CatchDistance = 3.5f;

        /// <summary>
        /// Horizontal distance at which the creature starts to look at a player (the catch distance, plus what a player covers between two updates).
        /// </summary>
        private const float RangeCheckDistance = 6f;

        private static readonly TimeSpan CatchRespawn = TimeSpan.FromMinutes(5d);

        private readonly IFactory<ISpellParameters> spellParametersFactory;

        private readonly Dictionary<uint, IPlayer> playersInRange = [];

        private ICreatureEntity entity;

        public EverstarFlitterflyEntityScript(
            IFactory<ISpellParameters> spellParametersFactory)
        {
            this.spellParametersFactory = spellParametersFactory;
        }

        public void OnLoad(ICreatureEntity owner)
        {
            entity = owner;
            entity.SetInRangeCheck(RangeCheckDistance);
        }

        public void OnEnterRange(IGridEntity gridEntity)
        {
            if (gridEntity is IPlayer player)
                playersInRange[player.Guid] = player;
        }

        public void OnExitRange(IGridEntity gridEntity)
        {
            playersInRange.Remove(gridEntity.Guid);
        }

        public void Update(double lastTick)
        {
            if (playersInRange.Count == 0 || !entity.IsAlive)
                return;

            foreach (IPlayer player in playersInRange.Values.ToList())
            {
                if (!player.IsAlive || player.Map != entity.Map)
                    continue;

                // the one that this player caught is not there for them
                if (player.DiscoveryManager.HasUncovered(entity))
                    continue;

                if (Vector3.Distance(entity.Position, player.Position) <= CatchDistance)
                    Catch(player);
            }
        }

        private void Catch(IPlayer player)
        {
            // gone for that player, back after a while
            player.DiscoveryManager.Uncover(entity, CatchRespawn);
            player.VisibilityUpdate();

            // the buff of an earlier catch ends before the new one starts: cast again on top of it the buffs piled up, and so did their visuals (found with the user: a butterfly
            // more around the player for each catch, the effect has to start again and not add up)
            ISpell previous = player.GetSpellBySpellId(ButterflyBuffSpell4Id);
            if (previous is { IsFinished: false })
                previous.Finish();

            ISpellParameters spellParameters = spellParametersFactory.Resolve();
            spellParameters.PrimaryTargetId        = player.Guid;
            spellParameters.UserInitiatedSpellCast = false;
            player.CastSpell(ButterflyBuffSpell4Id, spellParameters);

            player.ChallengeManager.AddProgress(FlitterflyChaserChallengeId, 1u);
            player.AchievementManager.UpdateAchievement(player, FlitterFlyinAchievementId);
        }
    }
}
