using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;
using NexusForever.Shared.Game;
using Path = NexusForever.Game.Static.PlayerPath.Path;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// The state of the Scientist puzzle of the Blighted Tunnel of the Everstar Grove and the door that it opens.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (from a video of the Scientist missions of the zone by CutenessDoom and the client data): about halfway through the Blighted Tunnel there is
    /// a locked door ("Barkblight Scientist Door", creature 59086) that only the Scientists open. Scanning the red control panel of the door
    /// ("Door Control Panel", 59084, "Outer Eldan Security Panel") "activates the puzzle just next to it": three glowing panels ("Eldan Security Panel", left 52888,
    /// center 52889 and right 52890, "Activating" with a cast of 2 seconds) that all three have to be lit at once, "one click by activating the middle panel first".
    /// Once they are the controls turn green (the client shows the control panel of the door differently for a player that has the achievement 5269 "Scientific
    /// Theory", "You activated the panels in the Blighted Tunnel"), the Scientist scans the control again to open the door and gets to a datacube inside. The door closes
    /// again after a short time (the spell 49876 "Opening Door" of the controls lasts 15 seconds), and an inner control panel (59085, "Inner Eldan Security Panel")
    /// that the players of every path can use opens it from the inside, so that nobody is locked in.
    /// </para>
    /// <para>
    /// The panels that are lit for a player are shown by the client from what the player is under: the priority prerequisites of the three creatures are "under
    /// the spell 27233, 27234 and 27235" (spells with a Fluff effect that has no duration, that stay until they are cancelled). They are the state of the puzzle of the player.
    /// </para>
    /// <para>
    /// TODO: not compared to retail. The rule of the panels (each one switches itself and its neighbours, from all three dark) is a guess that makes the middle
    /// panel the one click solution of the video; whether the first scan of the control does anything else than starting the puzzle, whether the panels
    /// answer before it, and where the lit panels stay when the Scientist leaves (the spells do not survive a logout) are not known.
    /// </para>
    /// </remarks>
    internal static class BlightedTunnelPuzzle
    {
        // "Scientific Theory"
        public const ushort AchievementId = 5269;

        // "Door Control Panel - Scientist Puzzle", "Scan Door control panel": a hidden achievement whose only use is the prerequisite of the panels, that the client
        // only makes active for a Scientist that has it and has not solved the puzzle yet (and the control is active for the one that has "Scientific Theory"
        // or all three panels lit)
        public const ushort PuzzleStartedAchievementId = 5282;

        public const uint LeftPanelCreatureId = 52888u;

        // the spells that make the panels lit for the player: left, center, right
        public static readonly uint[] PanelSpells = [27233u, 27234u, 27235u];

        // the panels of each player that are lit
        public static readonly Dictionary<uint, bool[]> Lit = [];

        // the door, loaded with its own script
        public static IDoorEntity Door { get; set; }

        public static bool IsSolved(IPlayer player)
        {
            return player.AchievementManager.HasCompletedAchievement(AchievementId);
        }

        /// <summary>
        /// Start the puzzle for the Scientist: the panels are active for them.
        /// </summary>
        public static void Start(IPlayer player)
        {
            if (player.Path != Path.Scientist)
                return;

            if (!player.AchievementManager.HasCompletedAchievement(PuzzleStartedAchievementId))
                player.AchievementManager.GrantAchievement(PuzzleStartedAchievementId);
        }

        public static void OpenDoor()
        {
            if (Door?.Map != null && !Door.IsOpen)
                Door.OpenDoor();
        }

        /// <summary>
        /// Make the lit panels of the player the ones supplied: what the client shows is the spells that the player is under.
        /// </summary>
        public static void Show(IPlayer player, bool[] lit, IFactory<ISpellParameters> spellParametersFactory)
        {
            for (int i = 0; i < PanelSpells.Length; i++)
            {
                ISpell active = player.GetSpellBySpellId(PanelSpells[i]);
                if (lit[i] && active == null)
                {
                    ISpellParameters parameters = spellParametersFactory.Resolve();
                    parameters.PrimaryTargetId        = player.Guid;
                    parameters.UserInitiatedSpellCast = false;
                    player.CastSpell(PanelSpells[i], parameters);
                }
                else if (!lit[i] && active != null)
                    active.Finish();
            }
        }
    }

    /// <summary>
    /// A panel of the Scientist puzzle: it switches itself and the ones next to it for the Scientist that activates it, and the achievement "Scientific
    /// Theory" is theirs when the three are lit.
    /// </summary>
    [ScriptFilterCreatureId(52888, 52889, 52890)]
    public class BlightedTunnelPanelEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private readonly IFactory<ISpellParameters> spellParametersFactory;

        private IWorldEntity entity;

        public BlightedTunnelPanelEntityScript(
            IFactory<ISpellParameters> spellParametersFactory)
        {
            this.spellParametersFactory = spellParametersFactory;
        }

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            if (activator.Path != Path.Scientist || BlightedTunnelPuzzle.IsSolved(activator))
                return;

            int index = (int)(entity.CreatureId - BlightedTunnelPuzzle.LeftPanelCreatureId);

            if (!BlightedTunnelPuzzle.Lit.TryGetValue(activator.Guid, out bool[] lit))
                BlightedTunnelPuzzle.Lit[activator.Guid] = lit = new bool[3];

            for (int i = Math.Max(0, index - 1); i <= Math.Min(lit.Length - 1, index + 1); i++)
                lit[i] = !lit[i];

            BlightedTunnelPuzzle.Show(activator, lit, spellParametersFactory);

            // solved: the panels stay lit
            if (lit.All(l => l))
            {
                BlightedTunnelPuzzle.Lit.Remove(activator.Guid);
                activator.AchievementManager.GrantAchievement(BlightedTunnelPuzzle.AchievementId);
            }
        }
    }

    /// <summary>
    /// The control panel on the outside of the door of the Blighted Tunnel: a Scientist scans it to start the puzzle and, once it is solved, to open the door.
    /// </summary>
    /// <remarks>
    /// TODO: the first test could not select the control (the client makes it active only once the puzzle is solved), so a Scientist that comes within
    /// <see cref="StartRange"/> of it also starts the puzzle, which retail only does with the scan. A script of an entity is only loaded when it is an
    /// <see cref="IOwnedScript{T}"/>: the first version of this one was not and never ran, so the door never opened.
    /// </remarks>
    [ScriptFilterCreatureId(59084)]
    public class BlightedTunnelDoorControlEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private const float StartRange = 10f;

        private IWorldEntity entity;

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
            entity.SetInRangeCheck(StartRange);
        }

        public void OnEnterRange(IGridEntity gridEntity)
        {
            if (gridEntity is IPlayer player)
                BlightedTunnelPuzzle.Start(player);
        }

        public void OnScan(IPlayer scanner)
        {
            if (BlightedTunnelPuzzle.IsSolved(scanner))
                BlightedTunnelPuzzle.OpenDoor();
            else
                BlightedTunnelPuzzle.Start(scanner);
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            if (activator.Path == Path.Scientist && BlightedTunnelPuzzle.IsSolved(activator))
                BlightedTunnelPuzzle.OpenDoor();
        }
    }

    /// <summary>
    /// The control panel on the inside of the door: the players of every path open the door with it to leave.
    /// </summary>
    [ScriptFilterCreatureId(59085)]
    public class BlightedTunnelInnerDoorControlEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        public void OnLoad(IWorldEntity owner)
        {
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            BlightedTunnelPuzzle.OpenDoor();
        }
    }

    /// <summary>
    /// The door of the Blighted Tunnel: it closes by itself 15 seconds after it opened (what "Opening Door", the spell of the controls, lasts).
    /// </summary>
    [ScriptFilterCreatureId(59086)]
    public class BlightedTunnelDoorEntityScript : IDoorEntityScript, IOwnedScript<IDoorEntity>
    {
        private static readonly TimeSpan OpenTime = TimeSpan.FromSeconds(15d);

        private IDoorEntity door;
        private UpdateTimer closeTimer;

        public void OnLoad(IDoorEntity owner)
        {
            door = owner;
            BlightedTunnelPuzzle.Door = owner;
        }

        public void OnOpenDoor()
        {
            closeTimer = new UpdateTimer(OpenTime);
        }

        public void OnDoorClose()
        {
            closeTimer = null;
        }

        public void Update(double lastTick)
        {
            if (closeTimer == null)
                return;

            closeTimer.Update(lastTick);
            if (!closeTimer.HasElapsed)
                return;

            closeTimer = null;
            door.CloseDoor();
        }
    }
}
