using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.Game.Spell.Effect.Handler
{
    /// <remarks>
    /// DataBits00 is the item and DataBits01 the amount (the "WL- PathSoldier" spells of the Weapon Lockbox give 1 of an item with charges, which start full).
    /// </remarks>
    [SpellEffectHandler(SpellEffectType.GiveItemToPlayer)]
    public class SpellEffectGiveItemToPlayerHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        #region Dependency Injection

        private readonly ILogger<SpellEffectGiveItemToPlayerHandler> log;

        public SpellEffectGiveItemToPlayerHandler(
            ILogger<SpellEffectGiveItemToPlayerHandler> log)
        {
            this.log = log;
        }

        #endregion

        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (target is not IPlayer player)
                return SpellEffectExecutionResult.Ok;

            IItemInfo itemInfo = ItemManager.Instance.GetItemInfo(data.DataBits00);
            if (itemInfo == null)
            {
                log.LogWarning($"Spell {executionContext.Spell.Spell4Id} gives unknown item {data.DataBits00}!");
                return SpellEffectExecutionResult.Ok;
            }

            player.Inventory.ItemCreate(InventoryLocation.Inventory, itemInfo, Math.Max(data.DataBits01, 1u), ItemUpdateReason.SpellEffect, itemInfo.Entry.MaxCharges);
            return SpellEffectExecutionResult.Ok;
        }
    }
}
