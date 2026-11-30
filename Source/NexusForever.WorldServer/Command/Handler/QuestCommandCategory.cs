using System.Linq;
using System.Numerics;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Chat;
using NexusForever.Game.Quest;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.RBAC;
using NexusForever.Game.Static.Chat;
using NexusForever.Shared;
using NexusForever.WorldServer.Command.Context;
using NexusForever.WorldServer.Command.Convert;
using NexusForever.WorldServer.Command.Static;

namespace NexusForever.WorldServer.Command.Handler
{
    [Command(Permission.Quest, "A collection of commands to manage quests for a character.", "quest")]
    [CommandTarget(typeof(IPlayer))]
    public class QuestCommandCategory : CommandCategory
    {
        [Command(Permission.QuestList, "List all active quests.", "list")]
        public void HandleQuestList(ICommandContext context)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"Active quests for {context.GetTargetOrInvoker<IPlayer>().Name}");
            builder.AppendLine("=============================");
            context.SendMessage(builder.ToString());
            foreach (Quest quest in context.GetTargetOrInvoker<IPlayer>().QuestManager.GetActiveQuests())
            {
                var chatBuilder = new ChatMessageBuilder
                {
                    Type = ChatChannelType.System,
                    Text = $"({quest.Id}) "
                };
                chatBuilder.AppendQuest(quest.Id);
                context.GetTargetOrInvoker<IPlayer>().Session.EnqueueMessageEncrypted(chatBuilder.Build());
            }
        }

        [Command(Permission.QuestAdd, "Add a new quest to character.", "add")]
        public void HandleQuestAdd(ICommandContext context,
            [Parameter("Quest entry id to add to character.")]
            ushort questId)
        {
            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null)
            {
                context.SendMessage($"Quest id {questId} is invalid!");
                return;
            }

            context.GetTargetOrInvoker<IPlayer>().QuestManager.QuestAdd(info);
        }

        [Command(Permission.QuestAchieve, "Achieve an existing quest by completing all objectives for character.", "achieve")]
        public void HandleQuestAchieve(ICommandContext context,
            [Parameter("Quest entry id to achieve for character.")]
            ushort questId)
        {
            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null)
            {
                context.SendMessage($"Quest id {questId} is invalid!");
                return;
            }

            context.GetTargetOrInvoker<IPlayer>().QuestManager.QuestAchieve(questId);
        }

        [Command(Permission.QuestAchieveObjective, "Achieve a single objective for an existing quest for character.", "achieveobjective")]
        public void HandleQuestAchieveObjective(ICommandContext context,
            [Parameter("Quest entry id to achieve for character.")]
            ushort questId,
            [Parameter("Quest objective index to achieve for character.")]
            byte index)
        {
            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null)
            {
                context.SendMessage($"Quest id {questId} is invalid!");
                return;
            }

            context.GetTargetOrInvoker<IPlayer>().QuestManager.QuestAchieveObjective(questId, index);
        }

        [Command(Permission.QuestObjective, "Update all quest objectives with type for character.", "objective")]
        public void HandleQuestObjective(ICommandContext context,
            [Parameter("Quest objective type for objectives to update.", ParameterFlags.None, typeof(EnumParameterConverter<QuestObjectiveType>))]
            QuestObjectiveType type,
            [Parameter("Data value to match quest objectives against.")]
            uint data,
            [Parameter("Progress to increment matching quest objectives.")]
            uint? progress)
        {
            progress ??= 1u;
            context.GetTargetOrInvoker<IPlayer>().QuestManager.ObjectiveUpdate(type, data, progress.Value);
        }

        [Command(Permission.QuestResetObjective, "Reset a single objective's progress back to zero for an existing quest for character.", "resetobjective")]
        public void HandleQuestResetObjective(ICommandContext context,
            [Parameter("Quest entry id to reset an objective for.")]
            ushort questId,
            [Parameter("Quest objective index to reset for character.")]
            byte index)
        {
            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null)
            {
                context.SendMessage($"Quest id {questId} is invalid!");
                return;
            }

            context.GetTargetOrInvoker<IPlayer>().QuestManager.QuestResetObjective(questId, index);
        }

        [Command(Permission.QuestAdd, "Replay the cinematic of quest 3486 (the Ancient Tower powers up) without touching the quest.", "towercinematic")]
        public void HandleQuestTowerCinematic(ICommandContext context,
            [Parameter("Spline2 camera of the shot (default 3881).")]
            uint? spline,
            [Parameter("Length of the shot in milliseconds (default 4000).")]
            uint? length)
        {
            INorthernWildsTowerRestored cinematic = LegacyServiceProvider.Provider.GetService<ICinematicFactory>().CreateCinematic<INorthernWildsTowerRestored>() as INorthernWildsTowerRestored;
            if (spline.HasValue)
                cinematic.CameraSpline = spline.Value;
            if (length.HasValue)
                cinematic.SceneLength = length.Value;

            context.GetTargetOrInvoker<IPlayer>().CinematicManager.QueueCinematic(cinematic);
        }

        [Command(Permission.QuestAdd, "Replay the cinematic of quest 3673 (the rescue ship lands, takes off and is shot down) without touching the quest, to tune where the ship is and its timing.", "thaydcinematic")]
        public void HandleQuestThaydCinematic(ICommandContext context,
            [Parameter("X where the ship lands (default 4386).")]
            float? x,
            [Parameter("Y of the ship (default the height of the terrain).")]
            float? y,
            [Parameter("Z where the ship lands (default -5603).")]
            float? z,
            [Parameter("Which way the ship faces once landed, in degrees (default 19, the heading of the end of its flight).")]
            float? angle,
            [Parameter("Milliseconds after the start at which the ship takes off (default 35000).")]
            uint? takeoff,
            [Parameter("Milliseconds after the start at which the ship is hit and falls (default 38200; its explosion is at 53.5 seconds).")]
            uint? death,
            [Parameter("Spline2 camera of the shot (default 3877, its twin is 4000).")]
            uint? spline,
            [Parameter("false: the actors do not follow splines (the ship is on the ground from the start, nobody moves), to find out whether that is what goes wrong (default true).")]
            bool? splines,
            [Parameter("Milliseconds that the flight of the ship lasts, up to its landing (default 8500).")]
            uint? arrival,
            [Parameter("Movement mode of the people that board the ship: 0 Walk (default, on the ground, hidden at the foot of the ramp), 1 Swim, 3 Free (climb the ramp, but were invisible).")]
            uint? boarders)
        {
            var cinematic = (IContactWithThayd)LegacyServiceProvider.Provider.GetService<ICinematicFactory>().CreateCinematic<IContactWithThayd>();
            System.Numerics.Vector3 position = cinematic.ShipPosition;
            cinematic.ShipPosition = new System.Numerics.Vector3(x ?? position.X, y ?? position.Y, z ?? position.Z);
            if (angle.HasValue)
                cinematic.ShipAngle = angle.Value * System.MathF.PI / 180f;
            if (takeoff.HasValue)
                cinematic.TakeoffDelay = takeoff.Value;
            if (death.HasValue)
                cinematic.DeathDelay = death.Value;
            if (spline.HasValue)
                cinematic.CameraSpline = spline.Value;
            if (splines.HasValue)
                cinematic.UseSplines = splines.Value;
            if (arrival.HasValue)
                cinematic.ArrivalDuration = arrival.Value;
            if (boarders.HasValue)
                cinematic.BoarderMode = boarders.Value;

            context.GetTargetOrInvoker<IPlayer>().CinematicManager.QueueCinematic(cinematic);
        }

        [Command(Permission.QuestAdd, "Replay the cinematic of quest 3963 (the Dominion shuttles of Camp Icefury lift off) without touching the quest or taking the player to Algoroc.", "shuttlecinematic")]
        public void HandleQuestShuttleCinematic(ICommandContext context,
            [Parameter("Milliseconds after the start at which the first shuttle lifts off (default 9800).")]
            uint? first,
            [Parameter("Milliseconds after the start at which the second shuttle lifts off (default 11600).")]
            uint? second,
            [Parameter("What makes the shuttles leave, a sum (default 25): 1 takeoff animation, 2 actors on 4050/4086, 4 actors on paths 3481/3482, 8 world shuttles on 4050/4086, 16 rotation of the spline, 32 Move state.")]
            uint? mode)
        {
            var cinematic = (INorthernWildsShuttlesDeparture)LegacyServiceProvider.Provider.GetService<ICinematicFactory>().CreateCinematic<INorthernWildsShuttlesDeparture>();
            if (first.HasValue)
                cinematic.FirstShuttleDelay = first.Value;
            if (second.HasValue)
                cinematic.SecondShuttleDelay = second.Value;
            if (mode.HasValue)
                cinematic.Mode = mode.Value;

            IPlayer player = context.GetTargetOrInvoker<IPlayer>();

            // the world shuttles are creatures of the world: the player only sees them from where the vision range of the map (128 units) reaches the pads of Camp Icefury
            if ((cinematic.Mode & 8u) != 0u)
            {
                float distance = Vector2.Distance(new Vector2(player.Position.X, player.Position.Z), new Vector2(4538f, -5177f));
                if (player.Map?.Entry?.Id != 426u || distance > 100f)
                {
                    context.SendMessage($"The shuttles of this cinematic are creatures of the world: stand at Camp Icefury, next to the Dominion shuttles (4538, -5177), and run the command again (you are {distance:0} units away, or in another zone).");
                    return;
                }
            }

            player.CinematicManager.QueueCinematic(cinematic);
        }

        [Command(Permission.QuestAdd, "Replay the cinematic of quest 6302 (Elderoot awakens) without touching the quest.", "elderootawakens")]
        public void HandleQuestElderootAwakens(ICommandContext context)
        {
            ICinematicBase cinematic = LegacyServiceProvider.Provider.GetService<ICinematicFactory>().CreateCinematic<IElderootAwakens>();
            context.GetTargetOrInvoker<IPlayer>().CinematicManager.QueueCinematic(cinematic);
        }

        [Command(Permission.QuestAdd, "Replay the cinematic of quest 8784 (Elderoot's destruction) without touching the quest, to check its timing.", "elderootcinematic")]
        public void HandleQuestElderootCinematic(ICommandContext context,
            [Parameter("Send Elderoot's voice clips from the server (default), false to leave them to the blimp's animation.")]
            bool? voices,
            [Parameter("0 the cinematic (default), 1 timing test of the blimp, 2 length test of the voice clips (wide camera and seconds counter).")]
            uint? mode,
            [Parameter("Milliseconds after the start at which the blimp appears (default 0).")]
            uint? blimpDelay,
            [Parameter("First number N of the animation Cinematic_Misc_N to play on the blimp, one blimp per number (default 20, the whole cinematic).")]
            uint? sequenceFrom,
            [Parameter("Last number N of the animation Cinematic_Misc_N to play on the blimp (default the first one).")]
            uint? sequenceTo,
            [Parameter("Rotation of the blimp around the vertical axis in degrees (default 180): the side the blimp comes from.")]
            float? angle,
            [Parameter("Spline2 camera for the shot where Elderoot looks at the sky, 12.3s to 15.1s (default 12368 as a fixed camera, raised and moved back, see skyRaise).")]
            uint? skyShot,
            [Parameter("Units to raise the fixed camera of the sky shot (default 3, 12368 is 4 units under the platform).")]
            float? skyRaise,
            [Parameter("Degrees added to the yaw of the fixed sky camera, to find the client's convention (default 0).")]
            float? skyYaw,
            [Parameter("Units to move the fixed camera of the sky shot back (default 5).")]
            float? skyBack,
            [Parameter("Degrees added to the pitch of the fixed sky camera, positive looks further up (default 0).")]
            float? skyPitch,
            [Parameter("How the fixed sky camera is pointed: 0 at a point in front of it (default), 1 with the rotation message.")]
            uint? skyMode,
            [Parameter("Parts to leave out to find what causes a problem: b effects bed, s ship (blimp), m audio mute, t the tree actor (Elderoot's reactions), eg. \"sb\".", ParameterFlags.Optional)]
            string exclude)
        {
            var cinematic = (IElderootBurns)LegacyServiceProvider.Provider.GetService<ICinematicFactory>().CreateCinematic<IElderootBurns>();
            cinematic.ExplicitVoices = voices ?? true;
            cinematic.Mode           = (ElderootBurnsMode)(mode ?? 0u);
            if (blimpDelay.HasValue)
                cinematic.BlimpDelay = blimpDelay.Value;

            foreach (char part in (exclude ?? string.Empty).ToLowerInvariant())
            {
                cinematic.Excluded |= part switch
                {
                    'b' => ElderootBurnsParts.Bed,
                    's' => ElderootBurnsParts.Blimp,
                    'm' => ElderootBurnsParts.Mute,
                    't' => ElderootBurnsParts.Tree,
                    _   => ElderootBurnsParts.None
                };
            }



            if (skyShot.HasValue)
                cinematic.SkyShotSpline = skyShot.Value;

            if (skyRaise.HasValue)
                cinematic.SkyShotRaise = skyRaise.Value;

            if (skyBack.HasValue)
                cinematic.SkyShotBack = skyBack.Value;

            cinematic.SkyShotYawOffset   = skyYaw ?? 0f;
            cinematic.SkyShotPitchOffset = skyPitch ?? 0f;
            cinematic.SkyShotMode        = skyMode ?? 0u;

            if (angle.HasValue)
                cinematic.BlimpAngle = angle.Value * (float)System.Math.PI / 180f;

            if (sequenceFrom.HasValue)
            {
                cinematic.BlimpSequenceFrom = sequenceFrom.Value;
                cinematic.BlimpSequenceTo   = sequenceTo ?? sequenceFrom.Value;
            }

            context.GetTargetOrInvoker<IPlayer>().CinematicManager.QueueCinematic(cinematic);
        }

        [Command(Permission.QuestAdd, "Replay the cinematic of quest 8784 with its sounds moved, to find when the explosions, the roar and the laughter belong.", "elderootaudio")]
        public void HandleQuestElderootAudio(ICommandContext context,
            [Parameter("Milliseconds after the start at which the effects bed starts, its attack sound is 10.5s into it (default 4000).")]
            uint? bedDelay,
            [Parameter("Milliseconds after the start at which Elderoot's roar and its subtitle start (default 14600).")]
            uint? roarDelay,
            [Parameter("Milliseconds after the start at which the Chua's laughter is played (default 24000).")]
            uint? laughDelay,
            [Parameter("Units to raise the fixed camera of the sky shot, as for elderootcinematic (default 3).")]
            float? skyRaise,
            [Parameter("Units to move the fixed camera of the sky shot back (default 5).")]
            float? skyBack,
            [Parameter("Degrees added to the yaw of the fixed sky camera, to find the client's convention (default 0).")]
            float? skyYaw,
            [Parameter("Degrees added to the pitch of the fixed sky camera, positive looks further up (default 0).")]
            float? skyPitch,
            [Parameter("How the fixed sky camera is pointed: 0 at a point in front of it (default), 1 with the rotation message.")]
            uint? skyMode)
        {
            var cinematic = (IElderootBurns)LegacyServiceProvider.Provider.GetService<ICinematicFactory>().CreateCinematic<IElderootBurns>();
            if (bedDelay.HasValue)
                cinematic.BedDelay = bedDelay.Value;

            if (roarDelay.HasValue)
                cinematic.RoarDelay = roarDelay.Value;

            if (laughDelay.HasValue)
                cinematic.LaughDelay = laughDelay.Value;

            if (skyRaise.HasValue)
                cinematic.SkyShotRaise = skyRaise.Value;

            if (skyBack.HasValue)
                cinematic.SkyShotBack = skyBack.Value;

            cinematic.SkyShotYawOffset   = skyYaw ?? 0f;
            cinematic.SkyShotPitchOffset = skyPitch ?? 0f;
            cinematic.SkyShotMode        = skyMode ?? 0u;

            context.GetTargetOrInvoker<IPlayer>().CinematicManager.QueueCinematic(cinematic);
        }

        [Command(Permission.QuestKill, "Update all quest objectives that require a kill with the given creature id.", "kill")]
        public void HandleQuestKill(ICommandContext context,
            [Parameter("Creature id to match quest objectives against.")]
            uint creatureId,
            [Parameter("Quantity to update quest objectives by.")]
            uint? quantity)
        {
            quantity ??= 1u;

            var target = context.GetTargetOrInvoker<IPlayer>();
            target.QuestManager.ObjectiveUpdate(QuestObjectiveType.KillCreature, creatureId, quantity.Value);
            target.QuestManager.ObjectiveUpdate(QuestObjectiveType.KillCreature2, creatureId, quantity.Value);

            foreach (uint targetGroupId in AssetManager.Instance.GetTargetGroupsForCreatureId(creatureId) ?? Enumerable.Empty<uint>())
            {
                target.QuestManager.ObjectiveUpdate(QuestObjectiveType.KillTargetGroup, targetGroupId, quantity.Value);
                target.QuestManager.ObjectiveUpdate(QuestObjectiveType.KillTargetGroups, targetGroupId, quantity.Value);
            }

            context.SendMessage($"Success! You've killed {quantity} of Creature ID: {creatureId}");
        }
    }
}
