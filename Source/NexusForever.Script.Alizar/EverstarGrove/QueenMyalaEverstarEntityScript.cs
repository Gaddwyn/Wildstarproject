using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Network.World.Message.Model;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Attached by creature id to "Queen Myala Everstar" (27730, quest 7499/8804 "The Arboretum" objective 3
    /// "Check in with Queen Myala Everstar", a QuestObjectiveType.TalkTo whose data-side dispatch is already
    /// wired generically via QuestManager.ObjectiveUpdate). The stationary-fallback fix (removing
    /// DefaultCombatAIEntityScript's idle-wander) did not resolve the actual problem: confirmed live the
    /// client never sends a single ClientEntityInteract for her (server log shows nothing at all, across
    /// several real click attempts) even though her dialogue data (GossipSetId, greeting text) and every other
    /// Creature2 field checked are structurally identical to Victor Lazarin, a dialogue NPC elsewhere in the
    /// same zone that works correctly. The client is deciding client-side that she offers no interaction, for
    /// a reason not identifiable from the data available here (not QuestIdGiven/QuestIdReceive - Victor's is
    /// no different in shape; not the wander script - Victor has the exact same DefaultCombatAIEntityScript
    /// fallback and still works).
    /// </summary>
    /// <remarks>
    /// Workaround rather than a real fix: since we can't make the client offer its own interaction prompt,
    /// this proactively opens the dialogue window and progresses the TalkTo objective the moment a player gets
    /// close, the same way a click normally would - unlike a real interaction, this fires on every approach
    /// (not just once), since there's no cheap way to know here whether a given player already finished this
    /// specific objective.
    /// </remarks>
    [ScriptFilterCreatureId(27730)]
    public class QueenMyalaEverstarEntityScript : INonPlayerScript, IOwnedScript<ICreatureEntity>
    {
        private const uint MyalaCreatureId = 27730;

        private ICreatureEntity entity;

        public void OnLoad(ICreatureEntity owner)
        {
            entity = owner;
            entity.SetInRangeCheck(5f);
        }

        public void OnEnterRange(IGridEntity rangeEntity)
        {
            if (rangeEntity is not IPlayer player)
                return;

            player.Session.EnqueueMessageEncrypted(new ServerDialogStart
            {
                DialogUnitId = entity.Guid
            });

            player.QuestManager.ObjectiveUpdate(QuestObjectiveType.TalkTo, MyalaCreatureId, 1u);
        }
    }
}
