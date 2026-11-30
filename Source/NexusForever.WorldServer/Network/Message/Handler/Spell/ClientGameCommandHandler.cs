using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Spell;
using NexusForever.Game.Static.Spell;
using NexusForever.Network;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Spell;

namespace NexusForever.WorldServer.Network.Message.Handler.Spell
{
    /// <remarks>
    /// Sent when a button of an action bar of the server (a <see cref="ShortcutSet"/>, see <c>ServerShowActionBar</c>) is used: <c>LimitedActionSetId</c> is the bar and
    /// <c>AbilityItemIndex</c> the button in it (found with the user: the 5 buttons of the Weapon Lockbox bar each logged an unhandled ClientGameCommand). Only the buttons whose
    /// shortcut is a spell of the floating bar shown by a spell (<see cref="IPlayer.GetFloatingBarSpell"/>) are handled, the housing bar (game commands) and the vehicle bars are not.
    /// </remarks>
    public class ClientGameCommandHandler : IMessageHandler<IWorldSession, ClientGameCommand>
    {
        #region Dependency Injection

        private readonly ILogger<ClientGameCommandHandler> log;

        public ClientGameCommandHandler(
            ILogger<ClientGameCommandHandler> log)
        {
            this.log = log;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientGameCommand gameCommand)
        {
            if ((ShortcutSet)gameCommand.LimitedActionSetId != ShortcutSet.FloatingSpellBar)
            {
                log.LogDebug($"{session.Player.Name} used button {gameCommand.AbilityItemIndex} of the bar {gameCommand.LimitedActionSetId}, not handled.");
                return;
            }

            uint spell4Id = session.Player.GetFloatingBarSpell(gameCommand.AbilityItemIndex);
            if (spell4Id == 0u)
            {
                log.LogDebug($"{session.Player.Name} used button {gameCommand.AbilityItemIndex} of the floating bar that is not a spell of a bar shown by a spell, not handled.");
                return;
            }

            log.LogInformation($"{session.Player.Name} cast spell {spell4Id} from button {gameCommand.AbilityItemIndex} of their floating action bar.");

            session.Player.CastSpell(spell4Id, new SpellParameters
            {
                PrimaryTargetId = gameCommand.TargetUnitId,
                TargetPosition  = gameCommand.TargetPosition
            });
        }
    }
}
