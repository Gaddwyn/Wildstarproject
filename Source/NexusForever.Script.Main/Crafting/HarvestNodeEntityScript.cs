using System.Linq;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Crafting;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared.Game;

namespace NexusForever.Script.Main.Crafting
{
    /// <summary>
    /// Attached programmatically (via <see cref="NexusForever.Game.Entity.HarvestUnitEntity.Initialise"/>) to
    /// every harvest node placement that doesn't have its own named entity_script. Gates the gather on the
    /// player's tradeskill tier and grants loot straight to them - same "no window, straight to inventory"
    /// pattern already used for combat/creature loot this session.
    /// </summary>
    /// <remarks>
    /// The node stays visible and simply rejects interaction while on cooldown, rather than actually
    /// despawning/respawning like a killed creature would - a full despawn/respawn visual cycle needs map
    /// spawn-lifecycle plumbing this pass didn't touch. TODO: revisit if that visual gap matters in practice.
    /// </remarks>
    [ScriptFilterScriptName("HarvestNodeEntityScript")]
    public class HarvestNodeEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private const double CooldownSeconds = 120d;

        private IHarvestUnitEntity entity;
        private readonly UpdateTimer cooldownTimer = new(CooldownSeconds, false);

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner as IHarvestUnitEntity;
        }

        public void Update(double lastTick)
        {
            cooldownTimer.Update(lastTick);
        }

        public void OnActivateCast(IPlayer activator)
        {
            Gather(activator);
        }

        public void OnActivate(IPlayer activator)
        {
            Gather(activator);
        }

        private void Gather(IPlayer activator)
        {
            if (entity == null || cooldownTimer.IsTicking)
                return;

            if (!CanGather(activator))
                return;

            // a full inventory leaves the node as it was
            if (entity.HarvestGrant(activator))
                cooldownTimer.Reset();
        }

        /// <summary>
        /// Returns whether <paramref name="activator"/>'s tradeskill tier meets this node's requirement, if any.
        /// </summary>
        private bool CanGather(IPlayer activator)
        {
            if (!entity.TradeskillHarvestingInfoId.HasValue)
                return true;

            TradeskillHarvestingInfoEntry harvestingInfoEntry = GameTableManager.Instance.TradeskillHarvestingInfo.GetEntry(entity.TradeskillHarvestingInfoId.Value);
            if (harvestingInfoEntry == null)
                return true;

            TradeskillTierEntry requiredTierEntry = GameTableManager.Instance.TradeskillTier.GetEntry(harvestingInfoEntry.TradeSkillTierId);
            if (requiredTierEntry == null)
                return true;

            IPlayerTradeskillEntry playerTradeskill = activator.TradeskillManager
                .FirstOrDefault(t => t.TradeskillId == (TradeskillType)requiredTierEntry.TradeSkillId);

            return playerTradeskill != null && playerTradeskill.Tier >= requiredTierEntry.Tier;
        }
    }
}
