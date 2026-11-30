using System.Collections;
using System.Numerics;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Crafting;
using NexusForever.Game.Static.Quest;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Crafting;
using NexusForever.Network.World.Message.Model.Shared;

namespace NexusForever.Game.Entity
{
    public class TradeskillManager : ITradeskillManager
    {
        private readonly IPlayer player;
        private readonly Dictionary<TradeskillType, IPlayerTradeskillEntry> tradeskills = new();
        private readonly List<IPlayerTradeskillEntry> deletedTradeskills = new();

        private readonly HashSet<uint> schematics = new();
        private readonly List<uint> newSchematics = new();

        /// <summary>
        /// Create a new <see cref="ITradeskillManager"/> from <see cref="IPlayer"/> database model.
        /// </summary>
        public TradeskillManager(IPlayer owner, CharacterModel model)
        {
            player = owner;
            foreach (CharacterTradeskillModel tradeskillModel in model.Tradeskill)
                tradeskills.Add((TradeskillType)tradeskillModel.TradeskillId, new PlayerTradeskillEntry(tradeskillModel));

            foreach (CharacterTradeskillSchematicModel schematicModel in model.TradeskillSchematics)
                schematics.Add(schematicModel.TradeskillSchematic2Id);
        }

        public bool HasTradeskill(TradeskillType tradeskill)
        {
            return tradeskills.ContainsKey(tradeskill);
        }

        /// <summary>
        /// Assign the supplied <see cref="TradeskillType"/> to the <see cref="IPlayer"/>.
        /// </summary>
        public void Learn(TradeskillType tradeskill)
        {
            if (GameTableManager.Instance.Tradeskill.GetEntry((ulong)tradeskill) == null)
                throw new ArgumentException($"{tradeskill} is not a recognised tradeskill.");

            if (HasTradeskill(tradeskill))
                throw new ArgumentException($"{tradeskill} is already known.");

            var entry = new PlayerTradeskillEntry(player.CharacterId, tradeskill, tier: 1, isActive: true);
            tradeskills.Add(tradeskill, entry);

            SendServerProfessionUpdate(entry);

            player.QuestManager.ObjectiveUpdate(QuestObjectiveType.LearnTradeskill, 0u, 1u);

            // tier 1 schematics are the profession's starting recipes - known immediately, no discovery needed
            foreach (TradeskillSchematic2Entry schematicEntry in GameTableManager.Instance.TradeskillSchematic2.Entries)
            {
                if (schematicEntry.TradeSkillId == (uint)tradeskill && schematicEntry.Tier == 1)
                    LearnSchematic(schematicEntry.Id);
            }
        }

        public bool HasSchematic(uint tradeskillSchematic2Id)
        {
            return schematics.Contains(tradeskillSchematic2Id);
        }

        /// <summary>
        /// Learn the supplied TradeskillSchematic2Id for the <see cref="IPlayer"/>, if not already known.
        /// </summary>
        public void LearnSchematic(uint tradeskillSchematic2Id, Vector2 discoveryCoordinates = default)
        {
            if (!schematics.Add(tradeskillSchematic2Id))
                return;

            newSchematics.Add(tradeskillSchematic2Id);

            player.QuestManager.ObjectiveUpdate(QuestObjectiveType.ObtainSchematic, tradeskillSchematic2Id, 1u);

            SendServerSchematicAddLearned(tradeskillSchematic2Id, discoveryCoordinates);
        }

        private void SendServerSchematicAddLearned(uint tradeskillSchematic2Id, Vector2 discoveryCoordinates)
        {
            TradeskillSchematic2Entry schematicEntry = GameTableManager.Instance.TradeskillSchematic2.GetEntry(tradeskillSchematic2Id);

            player.Session.EnqueueMessageEncrypted(new ServerSchematicAddLearned
            {
                TradeskillId            = (TradeskillType)(schematicEntry?.TradeSkillId ?? 0u),
                TradeskillSchematic2Id  = tradeskillSchematic2Id,
                DiscoveryCoordinates    = discoveryCoordinates
            });
        }

        /// <summary>
        /// Remove the supplied <see cref="TradeskillType"/> from the <see cref="IPlayer"/>.
        /// </summary>
        public void Drop(TradeskillType tradeskill)
        {
            if (!tradeskills.Remove(tradeskill, out IPlayerTradeskillEntry entry))
                throw new ArgumentException($"{tradeskill} is not known.");

            ((PlayerTradeskillEntry)entry).Delete();
            deletedTradeskills.Add(entry);
        }

        /// <summary>
        /// Execute a DB Save of the <see cref="CharacterContext"/>
        /// </summary>
        public void Save(CharacterContext context)
        {
            foreach (IPlayerTradeskillEntry entry in tradeskills.Values)
                entry.Save(context);

            foreach (IPlayerTradeskillEntry entry in deletedTradeskills)
                entry.Save(context);
            deletedTradeskills.Clear();

            foreach (uint schematicId in newSchematics)
            {
                context.Add(new CharacterTradeskillSchematicModel
                {
                    Id                     = player.CharacterId,
                    TradeskillSchematic2Id = schematicId
                });
            }
            newSchematics.Clear();
        }

        public void SendInitialPackets()
        {
            player.Session.EnqueueMessageEncrypted(new ServerProfessionsLoad
            {
                Tradeskills = tradeskills.Values.Select(BuildTradeskillInfo).ToList()
            });

            foreach (uint schematicId in schematics)
                SendServerSchematicAddLearned(schematicId, discoveryCoordinates: default);
        }

        private void SendServerProfessionUpdate(IPlayerTradeskillEntry entry)
        {
            player.Session.EnqueueMessageEncrypted(new ServerProfessionUpdate
            {
                Tradeskill = BuildTradeskillInfo(entry)
            });
        }

        private static TradeskillInfo BuildTradeskillInfo(IPlayerTradeskillEntry entry)
        {
            return new TradeskillInfo
            {
                TradeskillId             = entry.TradeskillId,
                TradeskillXp             = entry.Xp,
                IsActive                 = Convert.ToUInt32(entry.IsActive),
                PropertyProficiencyFlags = 0,
                TalentPoints             = 0
            };
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public IEnumerator<IPlayerTradeskillEntry> GetEnumerator()
        {
            return tradeskills.Values.GetEnumerator();
        }
    }
}
