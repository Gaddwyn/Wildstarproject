using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "Loftite Crystal" (11205, "Loftite Crystal - Q3485 - Northern Wilds - Jump Collect") of the Exo-Lab 729: the Loftite Crystal Fragments of the quest 3486 "Empowered Tower"
    /// (the virtual item 206, objective 4485: "Collect Loftite Crystal Fragments outside Exo-Lab 729 by jumping into them or by destroying Crystal Guardians") are taken by jumping into the crystals.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The crystals have no activation spell and no flag (10 of them are in the sniff, floating over the ground): nothing in the client data says what "jumping into them" is for the server. Like
    /// the flitterflies of the Everstar Grove, a crystal is taken by the player that comes within <see cref="CollectDistance"/> of it, in three dimensions, for a player that has the quest and
    /// has not got all the fragments yet. It is then gone for that player only and comes back after <see cref="Respawn"/> (a guess, like the distance).
    /// </para>
    /// <para>
    /// The fragments that the Crystal Guardians (11925) give when they are destroyed are the loot of the creature, as for any other creature.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(11205)]
    public class LoftiteCrystalEntityScript : INonPlayerScript, IOwnedScript<ICreatureEntity>
    {
        private const ushort QuestId = 3486;

        // "Loftite Crystal Fragment"
        private const uint FragmentVirtualItemId = 206u;

        // "Follow the power cables that lead north of the Ancient Tower", the objective before the collection (see EmpoweredTowerQuestScript)
        private const uint FollowCablesObjectiveId = 4987u;

        private const float CollectDistance    = 3f;
        private const float RangeCheckDistance = 8f;

        private static readonly TimeSpan Respawn = TimeSpan.FromMinutes(2d);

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

                // the one that this player took is not there for them
                if (player.DiscoveryManager.HasUncovered(entity))
                    continue;

                if (Vector3.Distance(entity.Position, player.Position) > CollectDistance || !NeedsFragments(player))
                    continue;

                player.DiscoveryManager.Uncover(entity, Respawn);
                player.VisibilityUpdate();

                // the collection comes after "Follow the power cables" (the objectives are sequential): a player that is among the crystals has followed them
                player.QuestManager.ObjectiveUpdate(FollowCablesObjectiveId, 1u);
                player.QuestManager.ObjectiveUpdate(QuestObjectiveType.VirtualCollect, FragmentVirtualItemId, 1u);
            }
        }

        /// <summary>
        /// Return whether the player has the quest and an objective to collect the fragments that is not done.
        /// </summary>
        private static bool NeedsFragments(IPlayer player)
        {
            IQuest quest = player.QuestManager.GetActiveQuest(QuestId);
            if (quest == null)
                return false;

            return quest.Any(o => o.ObjectiveInfo.Entry.Type == (uint)QuestObjectiveType.VirtualCollect
                && o.ObjectiveInfo.Entry.Data == FragmentVirtualItemId
                && !o.IsComplete());
        }
    }
}
