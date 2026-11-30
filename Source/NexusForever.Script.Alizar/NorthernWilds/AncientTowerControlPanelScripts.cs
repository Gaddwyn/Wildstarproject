using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Chat;
using NexusForever.Network.World.Message.Model.Chat;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// One of the three "Tower Control Panel" (creatures 11181 centre, 11188 and 11189, the consoles of the Ancient Tower that hold the crystals of the quest "Empowered Tower") for a Scientist: a
    /// scan gives a hint about the locked door of the Exo-Lab 729, and the achievement "Tower Control Panels" (3362, "Scan three control panels") ticks one entry for each console.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (from the video of the Scientist missions of the zone by CutenessDoom, "[Extra - Locked Door Hints] ~ 4149.20, -5726.24 Activate Wall Panels", from the client data, and from
    /// the user, who pointed at these consoles): the narrator says that "scientists can interact with" the panels of the tower "to uncover hints about the locked door", that this part is
    /// optional and that the puzzle itself is outside, at the Exo-Lab 729. The achievement has three checklist entries (bits 0, 1 and 2) that no table ties to an object. The three hints are the
    /// texts 460149 ("Scanning this console indicates that it's part of the locking mechanism of a portal system."), 460150 ("... the locking mechanism is enabled, but the portal it controls
    /// is not inside the tower.") and 460151 ("... the cables outside the tower lead to the locked portal."), in the video they are shown next to the console that was scanned.
    /// </para>
    /// <para>
    /// TODO: not compared to retail. Which hint and which entry go with which console (here the order of the creatures, which is the order of the quest checklist of the three consoles: the
    /// centre one, then 11188, then 11189) and who says the line (the Scientist Scanbot, as for the Scorched Livingroot Keeper) are guesses; no speech bubble is shown (a chat id of a unit that
    /// is not 0 makes the client drop the line, see <c>ScorchedLivingrootKeeperEntityScript</c>). The three lines of the Caretaker that the video shows in the chat while in the tower
    /// (584144 to 584146) are not played: nothing found says what sets them off. The creature "Security Panel" (50726, "Raw Scan Puzzle - Northern Wilds - Stratospire Tower", whose animation
    /// state follows the achievement) is not placed: its place is not known and it was not what the user meant.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(11181, 11188, 11189)]
    public class AncientTowerControlPanelEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // "Tower Control Panels"
        private const ushort AchievementId = 3362;

        // "Scientist Scanbot"
        private const uint SpeakerNameTextId = 115679u;

        // the consoles in the order of their entry of the achievement and of their hint
        private static readonly uint[] PanelCreatureIds = [11181u, 11188u, 11189u];
        private static readonly uint[] HintTextIds      = [460149u, 460150u, 460151u];

        private IWorldEntity entity;

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        public void OnScan(IPlayer scanner)
        {
            int index = Array.IndexOf(PanelCreatureIds, entity.CreatureId);
            if (index < 0)
                return;

            scanner.AchievementManager.UpdateChecklist(scanner, AchievementId, (uint)index);

            scanner.Session.EnqueueMessageEncrypted(new ServerChatNPC
            {
                Channel = new Channel
                {
                    ChatChannelId = ChatChannelType.NPCSay,
                    ChatId        = 0ul
                },
                UnitNameLocalizedTextId = SpeakerNameTextId,
                MessageLocalizedTextId  = HintTextIds[index]
            });
        }
    }
}
