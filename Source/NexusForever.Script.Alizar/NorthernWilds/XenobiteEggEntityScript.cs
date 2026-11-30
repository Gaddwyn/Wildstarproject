using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "Xenobite Egg" (12836) of Coldburrow Cavern, the target of the challenge "Xenobite Egg Smasher" (107, "Destroy Xenobite Eggs", 10 of them): a player destroys one by walking on it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Found with the user ("il faut marcher sur les oeufs pour les détruire mais cela ne fonctionne pas"): the egg is a creature of the faction "Friendly to all" that no player attacks, so the
    /// kill that the challenge counts (the target group 1854 is the egg) never came. The challenge counts a smashed egg like the catches of the Everstar Grove flitterflies
    /// (<c>EverstarFlitterflyEntityScript</c>), the way the egg is destroyed (the player walks into it) comes from the user.
    /// </para>
    /// <para>
    /// TODO: not compared to retail. Guessed: the distance of a step on an egg (1.8 units around it, 1.5 up or down), that the egg is only gone for the player that smashed it and comes back
    /// for them after 5 minutes (like the flitterflies), and that nothing else is done (no sound, no burst: no effect of the egg is known).
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(12836)]
    public class XenobiteEggEntityScript : INonPlayerScript, IOwnedScript<ICreatureEntity>
    {
        /// <summary>
        /// "Xenobite Egg Smasher".
        /// </summary>
        private const uint XenobiteEggSmasherChallengeId = 107u;

        /// <summary>
        /// Horizontal distance within which a player smashes the egg, and how far above or below it.
        /// </summary>
        private const float SmashDistance = 1.8f;
        private const float SmashHeight   = 1.5f;

        /// <summary>
        /// Horizontal distance at which the egg starts to look at a player (the smash distance, plus what a player covers between two updates, running).
        /// </summary>
        private const float RangeCheckDistance = 6f;

        private static readonly TimeSpan SmashRespawn = TimeSpan.FromMinutes(5d);

        private readonly Dictionary<uint, IPlayer> playersInRange = [];

        private ICreatureEntity entity;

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

                // the one that this player smashed is not there for them
                if (player.DiscoveryManager.HasUncovered(entity))
                    continue;

                Vector3 difference = entity.Position - player.Position;
                if (new Vector2(difference.X, difference.Z).Length() <= SmashDistance && MathF.Abs(difference.Y) <= SmashHeight)
                    Smash(player);
            }
        }

        private void Smash(IPlayer player)
        {
            // gone for that player, back after a while
            player.DiscoveryManager.Uncover(entity, SmashRespawn);
            player.VisibilityUpdate();

            // the first egg starts the challenge, like the first kill of the challenges that count kills
            player.ChallengeManager.AddProgress(XenobiteEggSmasherChallengeId, 1u);
        }
    }
}
