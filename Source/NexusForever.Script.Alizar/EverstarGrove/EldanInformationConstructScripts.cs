using System.Numerics;
using System.Text.RegularExpressions;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Static;
using NexusForever.Game.Static.Chat;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Chat;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// The Caretaker holograms that a Scientist made appear with the scan of the Eldan Information Construct, and who they are shown to.
    /// </summary>
    internal static class CaretakerHologramRegistry
    {
        // hologram -> guid of the player that scanned the construct
        public static readonly Dictionary<IWorldEntity, uint> Owners = [];
    }

    /// <summary>
    /// The "Eldan Information Construct" (creature 25040) of Exo-Lab 71, the Arboretum, in the Everstar Grove: a Scientist that scans it sees a small green
    /// hologram of the Caretaker appear and hears (reads) the progress report of the lab, and gets the achievements "More Information Than You Require" (5459) and "Information Construct" (5361).
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (from a video of the Scientist missions of the zone by CutenessDoom, where the report is read in the chat log, and from the client data):
    /// the report is a series of "NPC Say" lines of "The Caretaker", without any sound, that follow "Loading Caretaker Interface... Accessing Project Files..."
    /// (text 611453), then "Exo-Lab 71: Progress report" (539525) and the four lines 539527, 539528, 539529 and 539533 about Progenitor Ohmna and the
    /// plant sentience experiment of the lab. Each of them starts with a $(self.visual=...) tag: a gesture of the speaker, a model animation of the visual effects
    /// 17001 to 17007 whose lengths (4.667, 1.666, 2.5 and 4 seconds for the ones used here) are the lengths of the slots below.
    /// </para>
    /// <para>
    /// The tags are not something that the client takes out of a chat line: a first test showed them in the text, and that the client drops a line with any chat
    /// id but 0 (the id of the hologram, the player's, the biggest one). So the lines that have a tag (all but the first) are sent as custom text, without it, in the
    /// language of the client that the authentication keeps with the account (<see cref="IAccount.ClientLanguage"/>, English until the next login after it was
    /// added), and the gestures are not played: nothing found says how a unit is told to play one.
    /// </para>
    /// <para>
    /// TODO: not compared to retail. The creature of the hologram ("The Caretaker - SMALL_HoldoutONE_GREEN", 23584, a small green hologram of the Caretaker
    /// of the Algoroc Exo-Lab) and where it stands over the construct are guesses, the client data does not say which creature was used in this lab (it is half as
    /// big as the others of its model, the model scale of a unit cannot be set). In retail the pole of the construct goes down into its base while the hologram
    /// appears, here it stays. The construct is scanned once per character (see <c>ScannableCreatures</c>), so the report cannot be heard again.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(25040)]
    public class EldanInformationConstructEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // "More Information Than You Require" (5459, 1 point, "Science has finally unlocked the secrets of the Eldan information constructs"), that the video says
        // is earned with the first Eldan Information Construct that a Scientist scans, and "Information Construct" (5361), the hidden one of this zone
        private static readonly ushort[] AchievementIds = [5459, 5361];

        // The construct of the Exo-Lab 729 of the Northern Wilds (behind the locked door of the Scientist puzzle) is the same creature with another report, "the Stratospire", and gives
        // the first achievement above and the Caretaker Archive "ARCHIVE - SciCA15 - Stratospire" (3363, "You found a Scientist Caretaker Archive", zone 590).
        private static readonly ushort[] NorthernWildsAchievementIds = [5459, 3363];

        // the Northern Wilds (see ScannableCreatures)
        private const uint NorthernWildsZoneId = 590u;

        private const uint CaretakerCreatureId = 23584u;

        // from the position of the construct, which is about 2.4 units above the ground where the big green disc under its pole is, to over that disc
        private const float HologramHeight = -1.3f;

        // text of the line, and how long it takes before the next one (the length of the gesture that goes with it)
        private static readonly (uint TextId, double Seconds)[] EverstarReport =
        [
            (611453u, 2d),      // Loading Caretaker Interface... Accessing Project Files...
            (539525u, 1.7d),    // Exo-Lab 71: Progress report
            (539527u, 4.7d),    // Progenitor Ohmna has long been fascinated with the inherent potential for advancement present in all forms of life.
            (539528u, 4.7d),    // This installation houses her first foray into cultivating plant sentience, a previously unexplored avenue of genetic experimentation.
            (539529u, 2.5d),    // The Nexus Project requires creation of more aggressive and content-viable species than are her wont.
            (539533u, 4d)       // But Ohmna always strives to preserve the natural beauty and fundamental primal nature of any creature she works with.
        ];

        // The report of the Stratospire, found in the texts next to the welcome of the Exo-Lab 729 (460162 to 460165, with no title line "Progress report" of its own): the same
        // gestures as above (17002 1.7 s, 17006 4 s, 17001 4.7 s, 17003 2.5 s). TODO: not seen in a video, the lines and their order are the ones of the texts.
        private static readonly (uint TextId, double Seconds)[] NorthernWildsReport =
        [
            (611453u, 2d),      // Loading Caretaker Interface... Accessing Project Files...
            (460162u, 1.7d),    // Welcome to Exo-Lab 729, control module for the Stratospire.
            (460163u, 4d),      // This facility is capable of fusing two or more forms of primal power into focused energetic reactions.
            (460164u, 4.7d),    // The Stratospire is currently fusing the power of primal air concentrated in loftite crystals with primal water.
            (460165u, 2.5d)     // I am alarmed to report that the Stratospire has been in steady operation for centuries longer than intended, causing profound environmental effects.
        ];

        private sealed class Reading
        {
            public IPlayer Player { get; init; }
            public IWorldEntity Hologram { get; init; }
            public (uint TextId, double Seconds)[] Report { get; init; }
            public int Next { get; set; }
            public double TimeLeft { get; set; }
        }

        private static readonly Regex Tags = new(@"\$\([^)]*\)", RegexOptions.Compiled);

        private readonly ICreatureInfoManager creatureInfoManager;
        private readonly IGameTableManager gameTableManager;
        private readonly List<Reading> readings = [];

        private IWorldEntity entity;

        public EldanInformationConstructEntityScript(
            ICreatureInfoManager creatureInfoManager,
            IGameTableManager gameTableManager)
        {
            this.creatureInfoManager = creatureInfoManager;
            this.gameTableManager    = gameTableManager;
        }

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        public void OnScan(IPlayer scanner)
        {
            // scanning it again while the report is being read does not start it over
            if (readings.Any(r => r.Player == scanner))
                return;

            bool northernWilds = IsInNorthernWilds();

            foreach (ushort achievementId in northernWilds ? NorthernWildsAchievementIds : AchievementIds)
            {
                if (!scanner.AchievementManager.HasCompletedAchievement(achievementId))
                    scanner.AchievementManager.GrantAchievement(achievementId);
            }

            IWorldEntity hologram = null;
            ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(CaretakerCreatureId);
            if (creatureInfo != null)
            {
                hologram = entity.SummonFactory.Summon(creatureInfo, entity.Position + new Vector3(0f, HologramHeight, 0f), entity.Rotation);
                CaretakerHologramRegistry.Owners[hologram] = scanner.Guid;
                scanner.VisibilityUpdate();
            }

            readings.Add(new Reading
            {
                Player   = scanner,
                Hologram = hologram,
                Report   = northernWilds ? NorthernWildsReport : EverstarReport
            });
        }

        /// <summary>
        /// Return whether the construct is in the Northern Wilds (the Exo-Lab 729) and not in the Everstar Grove.
        /// </summary>
        private bool IsInNorthernWilds()
        {
            WorldZoneEntry zone = entity.Zone;
            for (int depth = 0; zone != null && depth < 8; depth++)
            {
                if (zone.Id == NorthernWildsZoneId)
                    return true;

                zone = zone.ParentZoneId != 0u ? gameTableManager.WorldZone.GetEntry(zone.ParentZoneId) : null;
            }

            return false;
        }

        public void Update(double lastTick)
        {
            if (readings.Count == 0)
                return;

            foreach (Reading reading in readings.ToList())
            {
                // the Scientist left: the report stops
                if (reading.Player.Map != entity.Map)
                {
                    Finish(reading);
                    continue;
                }

                reading.TimeLeft -= lastTick;
                if (reading.TimeLeft > 0d)
                    continue;

                if (reading.Next >= reading.Report.Length)
                {
                    Finish(reading);
                    continue;
                }

                (uint textId, double seconds) = reading.Report[reading.Next++];
                reading.TimeLeft = seconds;

                SendLine(reading, textId);
            }
        }

        /// <summary>
        /// Send a line of the report to the Scientist as what "The Caretaker" says.
        /// </summary>
        private void SendLine(Reading reading, uint textId)
        {
            var channel = new Channel
            {
                ChatChannelId = ChatChannelType.NPCSay,
                ChatId        = 0ul
            };

            uint nameTextId = reading.Hologram?.CreatureInfo?.Entry.LocalizedTextIdName ?? 0u;

            string text = GetText(reading.Player.Account.ClientLanguage, textId);
            if (text == null || !Tags.IsMatch(text))
            {
                // nothing to take out of it: the client has the text in its own language
                reading.Player.Session.EnqueueMessageEncrypted(new ServerChatNPC
                {
                    Channel                 = channel,
                    UnitNameLocalizedTextId = nameTextId,
                    MessageLocalizedTextId  = textId
                });
                return;
            }

            reading.Player.Session.EnqueueMessageEncrypted(new ServerChatNPCCustom
            {
                Channel                 = channel,
                UnitNameLocalizedTextId = nameTextId,
                CustomChatText          = Tags.Replace(text, "")
            });
        }

        private string GetText(Language language, uint textId)
        {
            TextTable table = language switch
            {
                Language.French => gameTableManager.TextFrench,
                Language.German => gameTableManager.TextGerman,
                _               => gameTableManager.TextEnglish
            };

            return table?.GetEntry(textId) ?? gameTableManager.TextEnglish?.GetEntry(textId);
        }

        private void Finish(Reading reading)
        {
            readings.Remove(reading);

            if (reading.Hologram == null)
                return;

            CaretakerHologramRegistry.Owners.Remove(reading.Hologram);
            reading.Hologram.RemoveFromMap();
        }
    }

    /// <summary>
    /// The hologram of the Caretaker that the scan of the Eldan Information Construct makes appear: only the Scientist that scanned it sees it.
    /// </summary>
    [ScriptFilterCreatureId(23584)]
    public class EldanCaretakerHologramEntityScript : IWorldEntityScript, ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        private IWorldEntity entity;

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        public bool CanSeeMe(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player)
                return true;

            return !CaretakerHologramRegistry.Owners.TryGetValue(entity, out uint ownerGuid) || player.Guid == ownerGuid;
        }
    }
}
