using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.GameTable;
using NexusForever.Game.Static.Reputation;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model;

namespace NexusForever.Game.Entity
{
    public class TaxiManager : ITaxiManager
    {
        private readonly IPlayer owner;
        private readonly ulong characterId;
        private readonly HashSet<uint> discovered = new();
        private readonly HashSet<uint> newlyDiscovered = new();

        /// <summary>
        /// Create a new <see cref="ITaxiManager"/> from <see cref="IPlayer"/> database model.
        /// </summary>
        public TaxiManager(IPlayer owner, CharacterModel model)
        {
            this.owner    = owner;
            characterId   = owner.CharacterId;
            foreach (CharacterTaxiNodeModel taxiNodeModel in model.TaxiNode)
                discovered.Add(taxiNodeModel.TaxiNodeId);
        }

        /// <summary>
        /// Returns whether the supplied TaxiNode id has been discovered by this character, either by visiting
        /// its kiosk or because <see cref="TaxiNodeEntry.AutoUnlockLevel"/> has been reached (e.g. major hub
        /// cities that unlock as you level, without ever requiring a physical visit).
        /// </summary>
        public bool IsDiscovered(uint taxiNodeId)
        {
            if (discovered.Contains(taxiNodeId))
                return true;

            TaxiNodeEntry entry = GameTableManager.Instance.TaxiNode.GetEntry(taxiNodeId);
            return entry != null && entry.AutoUnlockLevel > 0 && owner.Level >= entry.AutoUnlockLevel;
        }

        /// <summary>
        /// Mark the supplied TaxiNode id as discovered for this character and send it to the client.
        /// </summary>
        /// <remarks>
        /// The taxi map of the client only offers the routes through the nodes that the server says that the character discovered (and the ones that it unlocks itself with the level): the server
        /// used to send none, the taxi window was empty (the contribution of djjuno, NexusForever pull request 599, found the messages: ServerFlightPathAllowedNodeAdd 0x0186 and
        /// ServerFlightPathAllowedNodeAddList 0x0188).
        /// </remarks>
        public void Discover(uint taxiNodeId)
        {
            TaxiNodeEntry entry = GameTableManager.Instance.TaxiNode.GetEntry(taxiNodeId);
            if (entry == null)
                return;

            // TaxiNode.taxiNodeFactionEnum: 0 neutral, 1 Exile, 2 Dominion
            uint faction = owner.Faction1 switch
            {
                Faction.Exile    => 1u,
                Faction.Dominion => 2u,
                _                => 0u
            };

            if (entry.TaxiNodeFactionEnum != 0u && faction != 0u && entry.TaxiNodeFactionEnum != faction)
                return;

            if (!discovered.Add(taxiNodeId))
                return;

            newlyDiscovered.Add(taxiNodeId);

            owner.Session?.EnqueueMessageEncrypted(new ServerFlightPathAllowedNodeAdd
            {
                TaxiNodeId = taxiNodeId
            });
        }

        /// <summary>
        /// Send the TaxiNodes that this character discovered to the client.
        /// </summary>
        public void SendInitialPackets()
        {
            owner.Session.EnqueueMessageEncrypted(new ServerFlightPathAllowedNodeAddList
            {
                AllowedTaxiNodeIds = discovered.ToList()
            });
        }

        /// <summary>
        /// Save any newly discovered TaxiNode ids to the database.
        /// </summary>
        public void Save(CharacterContext context)
        {
            foreach (uint taxiNodeId in newlyDiscovered)
            {
                context.Add(new CharacterTaxiNodeModel
                {
                    Id         = characterId,
                    TaxiNodeId = taxiNodeId
                });
            }

            newlyDiscovered.Clear();
        }
    }
}
