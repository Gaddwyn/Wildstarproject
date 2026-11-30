using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.PlayerPath;
using NexusForever.Game.Static.RBAC;
using NexusForever.WorldServer.Command.Context;
using NexusForever.WorldServer.Command.Convert;
using NexusForever.WorldServer.Command.Static;

namespace NexusForever.WorldServer.Command.Handler
{
    [Command(Permission.Path, "A collection of commands to manage paths for a character.", "path")]
    [CommandTarget(typeof(IPlayer))]
    public class PathCommandCategory : CommandCategory
    {
        [Command(Permission.PathUnlock, "Unlock a path for character.", "unlock")]
        public void HandlePathUnlock(ICommandContext context,
            [Parameter("Path id to unlock.", ParameterFlags.None, typeof(EnumParameterConverter<Path>))]
            Path path)
        {
            context.GetTargetOrInvoker<IPlayer>().PathManager.UnlockPath(path);
        }

        [Command(Permission.PathActivate, "Activate a path for character.", "activate")]
        public void HandlePathActivate(ICommandContext context,
            [Parameter("Path id to activate.", ParameterFlags.None, typeof(EnumParameterConverter<Path>))]
            Path path)
        {
            context.GetTargetOrInvoker<IPlayer>().PathManager.ActivatePath(path);
        }

        [Command(Permission.PathXP, "Add XP to current path for character.", "xp")]
        public void HandlePathXP(ICommandContext context,
            [Parameter("XP amount to add to currency path.")]
            uint xp)
        {
            context.GetTargetOrInvoker<IPlayer>().PathManager.AddXp(xp);
        }

        [Command(Permission.PathMissionActivate, "Activate a path mission for character.", "mission")]
        public void HandlePathMissionActivate(ICommandContext context,
            [Parameter("Path mission id to activate.")]
            uint pathMissionId)
        {
            context.GetTargetOrInvoker<IPlayer>().PathManager.ActivateMission(pathMissionId);
            context.SendMessage($"Path mission {pathMissionId} activated.");
        }

        [Command(Permission.PathMissionActivate, "Send a progress to the Explorer cartography mission of the Everstar Grove (1674) with the percentage encoded one of four ways, to see which one the client shows: 0 percent as the objective flags, 1 as the state flags, 2 as that many bits set in the objective flags, 3 in both flags.", "cartography")]
        public void HandlePathCartography(ICommandContext context,
            [Parameter("Percent to show.")]
            uint percent,
            [Parameter("Encoding, 0 to 3.")]
            uint mode)
        {
            IPlayer player = context.GetTargetOrInvoker<IPlayer>();

            uint objectiveFlags = mode switch
            {
                0 or 3 => percent,
                2      => percent >= 32u ? uint.MaxValue : (1u << (int)percent) - 1u,
                _      => 0u
            };
            uint stateFlags = mode is 1 or 3 ? percent : 0u;

            player.Session.EnqueueMessageEncrypted(new NexusForever.Network.World.Message.Model.PlayerPath.ServerPathMissionUpdate
            {
                Mission = new NexusForever.Network.World.Message.Model.PlayerPath.Mission
                {
                    PathMissionId            = 1674u,
                    Completed                = false,
                    ObjectiveCompletionFlags = objectiveFlags,
                    StateFlags               = stateFlags,
                    State                    = PathMissionState.Started
                }
            });

            context.SendMessage($"Sent {percent} to mission 1674 with encoding {mode}: objective flags {objectiveFlags}, state flags {stateFlags}.");
        }

        [Command(Permission.PathMissionActivate, "Send raw values to the client in a mission activation, to find what makes it show a mission as started: the state is a number from 0 to 7 (0 none, 2 unlocked, 3 started, 4 complete in the server enum).", "probe")]
        public void HandlePathProbe(ICommandContext context,
            [Parameter("Path mission id.")]
            uint missionId,
            [Parameter("State, 0 to 7.")]
            uint state,
            [Parameter("Objective completion flags.")]
            uint objectiveFlags,
            [Parameter("State flags.")]
            uint stateFlags)
        {
            IPlayer player = context.GetTargetOrInvoker<IPlayer>();

            player.Session.EnqueueMessageEncrypted(new NexusForever.Network.World.Message.Model.PlayerPath.ServerPathMissionActivate
            {
                Missions =
                [
                    new NexusForever.Network.World.Message.Model.PlayerPath.Mission
                    {
                        PathMissionId            = missionId,
                        Completed                = false,
                        ObjectiveCompletionFlags = objectiveFlags,
                        StateFlags               = stateFlags,
                        State                    = (PathMissionState)state,
                        GiverUnitId              = 0u
                    }
                ]
            });

            context.SendMessage($"Activated mission {missionId} with state {state}, objective flags {objectiveFlags}, state flags {stateFlags}.");
        }

        [Command(Permission.PathMissionActivate, "Scan the creature that the Scientist has selected, as the scanbot will when it finishes a scan.", "scan")]
        public void HandlePathScan(ICommandContext context)
        {
            IPlayer player = context.GetTargetOrInvoker<IPlayer>();
            if (player.TargetGuid == null)
            {
                context.SendMessage("Select a creature to scan first.");
                return;
            }

            player.PathManager.ScanUnit(player.TargetGuid.Value);
            context.SendMessage($"Scan of unit {player.TargetGuid.Value} requested.");
        }

        [Command(Permission.PathMissionActivate, "Send an NPC say chat line with a localized text id four ways, to find out which one the client displays when the text has a $(self.visual=...) tag: the speaker is named Scientist Scanbot with chat id 0, Eldan Information Construct with the selected unit, The Caretaker with the player and Eldan Construct Hologram with 4294967295.", "chatnpc")]
        public void HandlePathChatNpc(ICommandContext context,
            [Parameter("Localized text id of the line, 539527 for the report of Exo-Lab 71.")]
            uint textId)
        {
            IPlayer player = context.GetTargetOrInvoker<IPlayer>();
            ulong target = player.TargetGuid ?? 0u;

            (uint nameTextId, ulong chatId)[] variants =
            [
                (115679u, 0ul),
                (209998u, target),
                (199040u, player.Guid),
                (347795u, 4294967295ul)
            ];

            foreach ((uint nameTextId, ulong chatId) in variants)
            {
                player.Session.EnqueueMessageEncrypted(new NexusForever.Network.World.Message.Model.Chat.ServerChatNPC
                {
                    Channel = new NexusForever.Network.World.Message.Model.Chat.Channel
                    {
                        ChatChannelId = NexusForever.Game.Static.Chat.ChatChannelType.NPCSay,
                        ChatId        = chatId
                    },
                    UnitNameLocalizedTextId = nameTextId,
                    MessageLocalizedTextId  = textId
                });
            }

            context.SendMessage($"Sent text {textId} four ways (selected unit {target}).");
        }

        [Command(Permission.PathMissionExperimentation, "Start a Scientist Experimentation attempt for an active path mission.", "experimentation")]
        public void HandlePathExperimentation(ICommandContext context,
            [Parameter("Path mission id to start an experimentation attempt for.")]
            uint pathMissionId)
        {
            context.GetTargetOrInvoker<IPlayer>().PathManager.RequestExperimentation(pathMissionId);
            context.SendMessage($"Experimentation requested for path mission {pathMissionId}.");
        }
    }
}
