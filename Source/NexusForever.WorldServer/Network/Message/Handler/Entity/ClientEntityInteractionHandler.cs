using System;
using System.Linq;
using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Settler;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.PlayerPath;
using NexusForever.Game.Static.PublicEvent;
using NexusForever.Game.Static.Quest;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;
using NexusForever.Script.Template;

namespace NexusForever.WorldServer.Network.Message.Handler.Entity
{
    public class ClientEntityInteractionHandler : IMessageHandler<IWorldSession, ClientEntityInteract>
    {
        #region Dependency Injection

        private readonly ILogger<ClientEntityInteractionHandler> log;

        private readonly IAssetManager assetManager;

        public ClientEntityInteractionHandler(
            ILogger<ClientEntityInteractionHandler> log,
            IAssetManager assetManager)
        {
            this.log          = log;
            this.assetManager = assetManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientEntityInteract entityInteraction)
        {
            IWorldEntity entity = session.Player.GetVisible<IWorldEntity>(entityInteraction.UnitId);
            if (entity != null)
            {
                session.Player.QuestManager.ObjectiveUpdate(QuestObjectiveType.ActivateEntity, entity.CreatureId, 1u);
                session.Player.QuestManager.ObjectiveUpdate(QuestObjectiveType.TalkTo, entity.CreatureId, 1u);

                foreach (uint targetGroupId in assetManager.GetTargetGroupsForCreatureId(entity.CreatureId) ?? Enumerable.Empty<uint>())
                {
                    session.Player.QuestManager.ObjectiveUpdate(QuestObjectiveType.TalkToTargetGroup, targetGroupId, 1u);
                    entity.Map.PublicEventManager.UpdateObjective(session.Player, PublicEventObjectiveType.TalkTo, targetGroupId, 1);
                }

                session.Player.PathManager.MissionObjectiveUpdate(PathMissionTrigger.ActivateEntity, entity.CreatureId, 0u, 1u);
                foreach (uint targetGroupId in assetManager.GetTargetGroupsForCreatureId(entity.CreatureId) ?? Enumerable.Empty<uint>())
                    session.Player.PathManager.MissionObjectiveUpdate(PathMissionTrigger.ActivateEntity, 0u, targetGroupId, 1u);

                // scripted NPCs that react to being clicked (eg. quest objectives completed by script)
                entity.InvokeScriptCollection<IWorldEntityScript>(s => s.OnInteract(session.Player));
            }

            switch (entityInteraction.Type)
            {
                case InteractionType.TalkTo: // Quest NPC
                {
                    session.EnqueueMessageEncrypted(new ServerDialogStart
                    {
                        DialogUnitId = entityInteraction.UnitId
                    });
                    break;
                }
                case InteractionType.Vendor: // Handle Vendor
                    // some non-vendor NonPlayerEntity's (props with a cast-time activation but no real vendor
                    // data behind them) also route through this event client-side - treat those as a plain
                    // dialogue interaction instead of trying (and failing) to open a shop
                    if (entity is INonPlayerEntity { VendorInfo: not null })
                        HandleVendor(session, entity);
                    else
                        session.EnqueueMessageEncrypted(new ServerDialogStart
                        {
                            DialogUnitId = entityInteraction.UnitId
                        });
                    break;
                case InteractionType.SettlerImprovement: // "InvokeSettlerBuild": the depot of a Settler hub (found with the user: the click on the depot arrives as this event)
                    if (entity != null && SettlerManager.IsDepot(entity.CreatureId))
                        SettlerManager.OpenBuildWindow(session.Player, entity);
                    else
                        log.LogWarning($"Received interaction event {entityInteraction.Type} from Entity {entityInteraction.UnitId} that is not a Settler depot.");
                    break;
                case InteractionType.Mail: // "MailboxActivate"
                    var mailboxEntity = session.Player.Map.GetEntity<IMailboxEntity>(entityInteraction.UnitId);
                    break;
                case InteractionType.TradeskillTrainer: // "InvokeTradeskillTrainerWindow"
                    // the trainer window itself (list of professions to learn) is rendered entirely
                    // client-side from its own Tradeskill.tbl copy - it doesn't need any tradeskill-specific
                    // payload from us, just the same generic dialog opener used for any other NPC interaction
                    if (entity is INonPlayerEntity { TradeskillTrainerId: not null })
                    {
                        session.EnqueueMessageEncrypted(new ServerDialogStart
                        {
                            DialogUnitId = entityInteraction.UnitId
                        });
                    }
                    break;
                case InteractionType.FlightPathSettler:
                case InteractionType.FlightPathNew:
                case InteractionType.FlightPath: // "InvokeTaxiWindow"
                    // the taxi map of the client offers the routes through the nodes that the server says that the character discovered (ServerFlightPathAllowedNodeAdd, sent by the taxi
                    // manager) and the one that it unlocks itself with the level: record the discovery and remember which kiosk this was, so ClientRapidTransportHandler can resolve an origin
                    // (the client never sends one).
                    if (entity is INonPlayerEntity { TaxiNodeId: not null } taxiEntity)
                    {
                        session.Player.TaxiManager.Discover(taxiEntity.TaxiNodeId.Value);
                        session.Player.CurrentTaxiNode = taxiEntity.TaxiNodeId.Value;

                        if (entityInteraction.Type == InteractionType.FlightPath)
                        {
                            session.EnqueueMessageEncrypted(new ServerDialogStart
                            {
                                DialogUnitId = entityInteraction.UnitId
                            });
                        }
                    }
                    break;
                case InteractionType.HousingGuildBroker: // "HousingGuildNeighborhoodBrokerOpen"
                case InteractionType.ConvertItem:
                case InteractionType.ConvertRep: // "ResourceConversionOpen"
                case InteractionType.Trainer: // "ToggleAbilitiesWindow"
                case InteractionType.Shuttle: // "InvokeShuttlePrompt"
                case InteractionType.Mannequin: // "MannequinWindowOpen"
                case InteractionType.Bank: // "ShowBank"
                case InteractionType.SharedRealmBank: // "ShowRealmBank"
                case InteractionType.Dye: // "ShowDye"
                case InteractionType.GuildRegistrar: // "GuildRegistrarOpen"
                case InteractionType.WarPartyRegistrar: // "WarPartyRegistrarOpen"
                case InteractionType.GuildBank: // "GuildBankerOpen"
                case InteractionType.WarPartyBank: // "WarPartyBankerOpen"
                case InteractionType.CommodityMarketplace: // "ToggleMarketplaceWindow"
                case InteractionType.ItemAuctionhouse: // "ToggleAuctionWindow"
                case InteractionType.EngravingStation: // "TradeskillEngravingStationOpen"
                case InteractionType.HousingMannequin: // "HousingMannequinOpen"
                case InteractionType.CityDirections: // "CityDirectionsList"
                case InteractionType.CREDDExchange: // "ToggleCREDDExchangeWindow"
                case InteractionType.CommunityRegistrar: // "CommunityRegistrarOpen"
                case InteractionType.ContractBoard: // "ContractBoardOpen"
                case InteractionType.Barber: // "BarberOpen"
                case InteractionType.MasterCraftsman: // "MasterCraftsmanOpen"
                default:
                    log.LogWarning($"Received unhandled interaction event {entityInteraction.Type} from Entity {entityInteraction.UnitId}");
                    break;
            }
        }

        private void HandleVendor(IWorldSession session, IWorldEntity worldEntity)
        {
            if (worldEntity is not INonPlayerEntity vendorEntity)
                throw new InvalidOperationException();

            if (vendorEntity.VendorInfo == null)
                throw new InvalidOperationException();

            session.Player.SelectedVendorInfo = vendorEntity.VendorInfo;

            ServerVendorItemsUpdated vendorItemsUpdated = vendorEntity.VendorInfo.Build();
            vendorItemsUpdated.Guid = vendorEntity.Guid;
            session.EnqueueMessageEncrypted(vendorItemsUpdated);
        }
    }
}
