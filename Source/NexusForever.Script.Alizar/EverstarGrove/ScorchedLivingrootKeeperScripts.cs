using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Chat;
using NexusForever.Network.World.Message.Model.Chat;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// The "Livingroot Keeper (Scorched)" (creature 28826) of the Elderoot Refuge: after Elderoot's death (quest 8784 achieved) the keepers that lived in symbiosis with the tree
    /// have perished, and a Scientist that scans one of them reads a line of lore.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (from a video of the Scientist missions of the zone by CutenessDoom, 5:22 to 5:26, and the client data): the scan makes the line appear in the chat log (and as a
    /// speech bubble) and it is the text 421996, which no table references, "It appears the Elder Tree and Livingroot Keepers had some sort of chemical symbiosis. Once the Elder
    /// Tree's life force was extinguished, so was the life force of the keepers." The creature (Description "Livingroot Keeper ( Scorched) - Flavor NPC") is only visible once quest
    /// 8784 is Achieved or Completed (<see cref="RefugeAftermathVisibilityEntityScript"/> does that part).
    /// </para>
    /// <para>
    /// TODO: not compared to retail. Who says the line (the video does not show a readable name: the scanbot is the guess, as it is the one that analyses what is scanned), where
    /// the keepers stand (no table has it, see the SQL of the refuge aftermath) and how the creature looks (the Scorched variant has the same display as the others, a dead
    /// pose is the guess) are not known. No bubble is shown: a chat id of a unit that is not 0 made the client drop the lines of the Eldan Information Construct.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(28826)]
    public class ScorchedLivingrootKeeperEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // "Scientist Scanbot"
        private const uint SpeakerNameTextId = 115679u;

        private const uint LoreTextId = 421996u;

        public void OnLoad(IWorldEntity owner)
        {
        }

        public void OnScan(IPlayer scanner)
        {
            scanner.Session.EnqueueMessageEncrypted(new ServerChatNPC
            {
                Channel = new Channel
                {
                    ChatChannelId = ChatChannelType.NPCSay,
                    ChatId        = 0ul
                },
                UnitNameLocalizedTextId = SpeakerNameTextId,
                MessageLocalizedTextId  = LoreTextId
            });
        }
    }
}
