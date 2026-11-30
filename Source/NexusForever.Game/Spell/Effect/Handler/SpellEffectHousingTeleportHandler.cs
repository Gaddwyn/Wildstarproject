using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Housing;
using NexusForever.Game.Abstract.Map.Lock;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Effect;
using NexusForever.Game.Abstract.Spell.Effect.Data;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Static.Spell;
using NexusForever.Game.Static.Spell.Effect;
using NexusForever.Shared;

namespace NexusForever.Game.Spell.Effect.Handler
{
    /// <summary>
    /// Recall - House (38408) and the stuck window recall (49882): the player goes to the entrance of their own residence, the way that the return button of the housing does.
    /// </summary>
    /// <remarks>
    /// The effect had no handler and nothing taught the spell (the contribution of djjuno, NexusForever pull request 599).
    /// </remarks>
    [SpellEffectHandler(SpellEffectType.HousingTeleport)]
    public class SpellEffectHousingTeleportHandler : ISpellEffectApplyHandler<ISpellEffectDefaultData>
    {
        #region Dependency Injection

        private readonly IGlobalResidenceManager globalResidenceManager;
        private readonly IMapLockManager mapLockManager;

        public SpellEffectHousingTeleportHandler(
            IGlobalResidenceManager globalResidenceManager,
            IMapLockManager mapLockManager)
        {
            this.globalResidenceManager = globalResidenceManager;
            this.mapLockManager         = mapLockManager;
        }

        #endregion

        /// <summary>
        /// Handle <see cref="ISpell"/> effect apply on <see cref="IUnitEntity"/> target.
        /// </summary>
        public SpellEffectExecutionResult Apply(ISpellExecutionContext executionContext, IUnitEntity target, ISpellTargetEffectInfo info, ISpellEffectDefaultData data)
        {
            if (target is not IPlayer player || !player.CanTeleport())
                return SpellEffectExecutionResult.Ok;

            IResidence residence = player.ResidenceManager.Residence;
            if (residence == null)
                return SpellEffectExecutionResult.Ok;

            IResidenceEntrance entrance = globalResidenceManager.GetResidenceEntrance(residence.PropertyInfoId);
            IMapLock mapLock = mapLockManager.GetResidenceLock(residence.Parent ?? residence);

            player.Rotation = entrance.Rotation.ToEuler();
            player.TeleportTo(entrance.Entry, entrance.Position, mapLock);

            return SpellEffectExecutionResult.Ok;
        }
    }
}
