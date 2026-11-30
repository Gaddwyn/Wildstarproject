using System.Numerics;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.AccountInventory;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Prerequisite;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Static;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.RapidTransport)]
    public class PrerequisiteCheckRapidTransport : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly IGameTableManager gameTableManager;
        private readonly IRapidTransportCostCalculator rapidTransportCostCalculator;

        public PrerequisiteCheckRapidTransport(
            IGameTableManager gameTableManager,
            IRapidTransportCostCalculator rapidTransportCostCalculator)
        {
            this.gameTableManager             = gameTableManager;
            this.rapidTransportCostCalculator = rapidTransportCostCalculator;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            // the only prerequisite of this type, 37806, is the caster cast prerequisite of every recall (Recall - Transmat 8568, Recall - House 38408, Teleport to Thayd 70864 and Illium 70865, the
            // stuck window recalls 49881 and 49882 through 37809) as well as of the Rapid Transport spells (82922 and 82956), and its failure text is "You cannot recall while in Unhealthy Time"
            // (NotEqual, object 2: found by the contribution of djjuno, NexusForever pull request 599). Unhealthy time (the play time limit) does not exist in the server, a player is never in it: a
            // recall, that has no taxi node, only needs the comparison to be NotEqual, the cost is the one of the rapid transport, that has one
            if (parameters.TaxiNode == null)
                return comparison != PrerequisiteComparison.Equal;

            if (!CanAffordRapidTransport(player, parameters))
            {
                parameters.CastResult ??= CastResult.RapidTransportInvalid;
                return false;
            }

            return true;
        }

        private bool CanAffordRapidTransport(IPlayer player, IPrerequisiteParameters parameters)
        {
            if (parameters.TaxiNode == null)
                return false;

            TaxiNodeEntry taxiNodeEntry = gameTableManager.TaxiNode.GetEntry(parameters.TaxiNode.Value);
            if (taxiNodeEntry == null)
                return false;

            if (player.Level < taxiNodeEntry.AutoUnlockLevel)
                return false;

            WorldLocation2Entry worldLocation = gameTableManager.WorldLocation2.GetEntry(taxiNodeEntry.WorldLocation2Id);
            if (worldLocation == null)
                return false;

            var destinationPosition = new Vector3(worldLocation.Position0, worldLocation.Position1, worldLocation.Position2);
            if (Vector3.Distance(player.Position, destinationPosition) < 200f)
                return false;

            GameFormulaEntry spellEntry = gameTableManager.GameFormula.GetEntry(1307);
            if (spellEntry == null)
                return false;

            if (player.SpellManager.GetSpellCooldown(spellEntry.Dataint0) > 0d)
            {
                ulong? serviceTokenPrice = rapidTransportCostCalculator.CalculateServiceTokenCost(parameters.TaxiNode.Value);
                if (serviceTokenPrice == null)
                    return false;

                if (!player.Account.CurrencyManager.CanAfford(AccountCurrencyType.ServiceToken, serviceTokenPrice.Value))
                {
                    parameters.CastResult = CastResult.ServiceTokensInsufficentFunds;
                    return false;
                }
            }
            else
            {
                ulong? creditPrice = rapidTransportCostCalculator.CalculateCreditCost(parameters.TaxiNode.Value, player.Map.Entry.Id, player.Position);
                if (creditPrice == null)
                    return false;

                if (!player.CurrencyManager.CanAfford(CurrencyType.Credits, creditPrice.Value))
                {
                    parameters.CastResult = CastResult.CasterVitalCostMoney;
                    return false;
                }
            }

            return true;
        }
    }
}
