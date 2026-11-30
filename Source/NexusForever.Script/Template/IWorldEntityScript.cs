using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Movement.Command;
using NexusForever.Game.Abstract.Entity.Movement.Command.Position;

namespace NexusForever.Script.Template
{
    public interface IWorldEntityScript : IGridEntityScript
    {
        /// <summary>
        /// Invoked when <see cref="IWorldEntity"/> is activated by a player (eg. right-clicked/interacted with).
        /// </summary>
        void OnActivate(IPlayer activator)
        {
        }

        /// <summary>
        /// Invoked when a player interacts with <see cref="IWorldEntity"/> (eg. clicks an NPC to talk to it), see
        /// ClientEntityInteractionHandler. Unlike <see cref="OnActivate"/> this is not a cast-time activation.
        /// </summary>
        void OnInteract(IPlayer interactor)
        {
        }

        /// <summary>
        /// Invoked when <see cref="IWorldEntity"/> is activated by a player via a cast-time activation.
        /// </summary>
        /// <remarks>
        /// Fires as soon as the activation is requested, before the client side interaction (if any) finishes -
        /// use <see cref="OnActivateSuccess"/> for logic that should only run once the activation has succeeded.
        /// </remarks>
        void OnActivateCast(IPlayer activator)
        {
        }

        /// <summary>
        /// Invoked when <see cref="IWorldEntity"/> is successfully activated by <see cref="IPlayer"/>.
        /// </summary>
        void OnActivateSuccess(IPlayer activator)
        {
        }

        /// <summary>
        /// Invoked when the scanbot of a Scientist finished scanning <see cref="IWorldEntity"/> (see <see cref="IPathManager.ScanUnit"/>).
        /// </summary>
        void OnScan(IPlayer scanner)
        {
        }

        /// <summary>
        /// Invoked when <see cref="IWorldEntity"/> is unsuccessfully activated by <see cref="IPlayer"/>.
        /// </summary>
        void OnActivateFail(IPlayer activator)
        {
        }

        /// <summary>
        /// Invoked when an <see cref="IEntityCommand"/> has finialised for <see cref="IWorldEntity"/>.
        /// </summary>
        void OnEntityCommandFinalise(IEntityCommand command)
        {
        }

        /// <summary>
        /// Invoked when <see cref="IWorldEntity"/> enters a zone.
        /// </summary>
        void OnEnterZone(IWorldEntity entity, uint zone)
        {
        }

        /// <summary>
        /// Invoked when <see cref="IWorldEntity"/> summons another <see cref="IWorldEntity"/>.
        /// </summary>
        /// <param name="entity"></param>
        void OnSummon(IWorldEntity summoned)
        {
        }

        /// <summary>
        /// Invoked when <see cref="IWorldEntity"/> unsummons another <see cref="IWorldEntity"/>.
        /// </summary>
        void OnUnsummon(IWorldEntity summoned)
        {
        }
    }
}
