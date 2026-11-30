using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Checks that the unit the prerequisite is about is a player: "IsPlayer, Equal" (143 of the 200 prerequisites of this type in the client data, e.g. 1050 on the knockdown and
    /// the camera shake of the dawngrazer stampede) and "IsPlayer, NotEqual" (36 of them) with no object id and no value.
    /// </summary>
    /// <remarks>
    /// Prerequisites are only evaluated for <see cref="IPlayer"/>s (the effects of a spell skip them for the other units), so the unit is always a player here: Equal is met, NotEqual is not.
    /// TODO: the 21 prerequisites of this type that have an object id or a value (the values seen are faction ids, 166, 167, 171, 219, ...) are not understood and still fail like they did
    /// when the type was not handled, a guess would give effects to units that should not get them.
    /// </remarks>
    [PrerequisiteCheck(PrerequisiteType.IsPlayer)]
    public class PrerequisiteCheckIsPlayer : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckIsPlayer> log;

        public PrerequisiteCheckIsPlayer(
            ILogger<PrerequisiteCheckIsPlayer> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            if (value != 0u || objectId != 0u)
            {
                log.LogWarning($"Unhandled value {value} and object id {objectId} for {PrerequisiteType.IsPlayer}!");
                return false;
            }

            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return true;
                case PrerequisiteComparison.NotEqual:
                    return false;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.IsPlayer}!");
                    return false;
            }
        }
    }
}
