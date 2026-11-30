using NexusForever.Game.Static.Loot;

namespace NexusForever.Game.Abstract.Entity
{
    public interface INonPlayerEntity : ICreatureEntity
    {
        IVendorInfo VendorInfo { get; }

        /// <summary>
        /// TradeskillType this entity teaches when interacted with, from Creature2Entry.TradeSkillIdTrainer -
        /// null if this entity isn't a tradeskill trainer.
        /// </summary>
        uint? TradeskillTrainerId { get; }

        /// <summary>
        /// TradeskillType this entity can be crafted at, from Creature2Entry.TradeSkillIdStation - null if this
        /// entity isn't a crafting station.
        /// </summary>
        uint? TradeskillStationId { get; }

        /// <summary>
        /// TaxiNode this entity represents when interacted with, from Creature2Entry.TaxiNodeId - null if this
        /// entity isn't a taxi kiosk.
        /// </summary>
        uint? TaxiNodeId { get; }

        /// <summary>
        /// Index used by checklist style quest objectives (eg. ActivateTargetGroupChecklist) to distinguish
        /// this specific placement from other members of the same target group.
        /// </summary>
        byte QuestChecklistIdx { get; }

        /// <summary>
        /// Returns whether or not this <see cref="INonPlayerEntity"/> has unlooted loot on its corpse, either
        /// directly grantable or pending resolution of a Need/Greed roll.
        /// </summary>
        bool CanLoot { get; }

        /// <summary>
        /// Send the list of lootable items on this corpse to <paramref name="player"/>, opening their loot window.
        /// </summary>
        void SendLootWindow(IPlayer player);

        /// <summary>
        /// Grant all remaining loot on this corpse to <paramref name="player"/> and clear it.
        /// </summary>
        /// <param name="notifyEmpty">
        /// Whether to tell the client the corpse has no more loot once granted (closes/clears whatever loot
        /// indicator it shows). Should stay false for the automatic grant-on-death path - there's no loot
        /// window to close there, and sending it immediately at death appears to make the client derez the
        /// corpse outright (observed: corpse vanishes at the moment of death instead of once actually looted).
        /// </param>
        void LootAll(IPlayer player, bool notifyEmpty = true);

        /// <summary>
        /// Record <paramref name="player"/>'s Need/Greed/Pass response to the corpse's current roll, if any.
        /// </summary>
        void HandleLootRollAction(IPlayer player, LootRollAction action);
    }
}
