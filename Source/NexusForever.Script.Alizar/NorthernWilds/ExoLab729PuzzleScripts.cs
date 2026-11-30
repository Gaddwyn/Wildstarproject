using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;
using NexusForever.Shared.Game;
using Path = NexusForever.Game.Static.PlayerPath.Path;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The state of the Scientist puzzle of the Exo-Lab 729 of the Northern Wilds and the door that it opens: the same puzzle as the one of the Blighted Tunnel of the Everstar Grove
    /// (<c>BlightedTunnelPuzzle</c>), with the creatures and the achievement of this zone.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (from the video of the Scientist missions of the zone by CutenessDoom and the client data): behind the Ancient Tower, up the stairs into the Exo-Lab 729, a locked door
    /// (18671, "NWilds Exo-Lab Scientist Door") that only a Scientist opens. Next to it three green panels (18662 left, 18669 centre and 18670 right, "Exo-Lab Security Panel", "Activating",
    /// a cast of 2 seconds) with only the middle one lit at first: "interact with it and you'll see the pattern change, you need to light all three panels at once to open the door", on the
    /// run of the video in the order middle, right, left, middle. Once they are, "the door will turn green and you can use it" (the control panels of the door, 18677 outside and 18678 inside
    /// "Door Control Panel", "Opening Door": the client makes the outside one active once the achievement 1249 "Scientific Theory" is done), and the achievement is the Scientist's.
    /// Behind the door a datacube (18690, "Eldan Secret: Northern Wilds" 3474), a wall to scan for lore and an Eldan Information Construct.
    /// </para>
    /// <para>
    /// The panels that are lit for a player are the ones that the player is under: the priority prerequisites of the three creatures are "under the spell 27233, 27234 and 27235"
    /// (Fluff spells with no duration, the same ones as in the Everstar Grove). The panels are active for a Scientist that has not got the achievement (the anim state prerequisite 8587).
    /// </para>
    /// <para>
    /// TODO: not compared to retail. The rule of the panels (each one switches itself and its neighbours) is a guess that fits the video: from "only the middle one lit", the clicks middle,
    /// right, left, middle give three lit panels. How the first state is shown (here the middle panel is lit for the Scientist when they come near, for a spell is how the client draws it),
    /// the places of the three panels (not in the sniff, placed from the layout of the Everstar Grove puzzle, mirrored, see the end of NorthernWilds.sql) and what happens to the lit
    /// panels when the Scientist leaves (the spells do not survive a logout) are not known.
    /// </para>
    /// </remarks>
    internal static class ExoLab729Puzzle
    {
        // "Scientific Theory", "You activated the panels within Exo-Lab 729"
        public const ushort AchievementId = 1249;

        // left, centre, right
        public static readonly uint[] PanelCreatureIds = [18662u, 18669u, 18670u];

        // the spells that make the panels lit for the player: left, centre, right
        public static readonly uint[] PanelSpells = [27233u, 27234u, 27235u];

        // what the panels show before any click: only the middle one is lit
        public static readonly bool[] InitialState = [false, true, false];

        // the panels of each player that are lit
        public static readonly Dictionary<uint, bool[]> Lit = [];

        // the door, loaded with its own script
        public static IDoorEntity Door { get; set; }

        public static bool IsSolved(IPlayer player)
        {
            return player.AchievementManager.HasCompletedAchievement(AchievementId);
        }

        /// <summary>
        /// Show the first state of the puzzle to a Scientist that has not solved it: only the middle panel is lit.
        /// </summary>
        public static void Start(IPlayer player, IFactory<ISpellParameters> spellParametersFactory)
        {
            if (player.Path != Path.Scientist || IsSolved(player) || Lit.ContainsKey(player.Guid))
                return;

            var lit = (bool[])InitialState.Clone();
            Lit[player.Guid] = lit;
            Show(player, lit, spellParametersFactory);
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
    /// A panel of the Scientist puzzle of the Exo-Lab 729: it switches itself and the ones next to it for the Scientist that activates it, and the achievement "Scientific Theory" is theirs
    /// when the three are lit.
    /// </summary>
    [ScriptFilterCreatureId(18662, 18669, 18670)]
    public class ExoLab729PanelEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private const float StartRange = 25f;

        private readonly IFactory<ISpellParameters> spellParametersFactory;

        private IWorldEntity entity;

        public ExoLab729PanelEntityScript(
            IFactory<ISpellParameters> spellParametersFactory)
        {
            this.spellParametersFactory = spellParametersFactory;
        }

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
            entity.SetInRangeCheck(StartRange);
        }

        public void OnEnterRange(IGridEntity gridEntity)
        {
            if (gridEntity is IPlayer player)
                ExoLab729Puzzle.Start(player, spellParametersFactory);
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            if (activator.Path != Path.Scientist || ExoLab729Puzzle.IsSolved(activator))
                return;

            int index = Array.IndexOf(ExoLab729Puzzle.PanelCreatureIds, entity.CreatureId);
            if (index < 0)
                return;

            ExoLab729Puzzle.Start(activator, spellParametersFactory);
            if (!ExoLab729Puzzle.Lit.TryGetValue(activator.Guid, out bool[] lit))
                return;

            for (int i = Math.Max(0, index - 1); i <= Math.Min(lit.Length - 1, index + 1); i++)
                lit[i] = !lit[i];

            ExoLab729Puzzle.Show(activator, lit, spellParametersFactory);

            // solved: the panels stay lit
            if (lit.All(l => l))
            {
                ExoLab729Puzzle.Lit.Remove(activator.Guid);
                activator.AchievementManager.GrantAchievement(ExoLab729Puzzle.AchievementId);
            }
        }
    }

    /// <summary>
    /// The control panel on the outside of the door: a Scientist that solved the puzzle opens the door with it.
    /// </summary>
    [ScriptFilterCreatureId(18677)]
    public class ExoLab729DoorControlEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        public void OnLoad(IWorldEntity owner)
        {
        }

        public void OnScan(IPlayer scanner)
        {
            if (ExoLab729Puzzle.IsSolved(scanner))
                ExoLab729Puzzle.OpenDoor();
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            if (activator.Path == Path.Scientist && ExoLab729Puzzle.IsSolved(activator))
                ExoLab729Puzzle.OpenDoor();
        }
    }

    /// <summary>
    /// The control panel on the inside of the door: the players of every path open the door with it to leave.
    /// </summary>
    [ScriptFilterCreatureId(18678)]
    public class ExoLab729InnerDoorControlEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        public void OnLoad(IWorldEntity owner)
        {
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            ExoLab729Puzzle.OpenDoor();
        }
    }

    /// <summary>
    /// The door of the Exo-Lab 729: it closes by itself 15 seconds after it opened (what "Opening Door", the spell of the controls, lasts).
    /// </summary>
    [ScriptFilterCreatureId(18671)]
    public class ExoLab729DoorEntityScript : IDoorEntityScript, IOwnedScript<IDoorEntity>
    {
        private static readonly TimeSpan OpenTime = TimeSpan.FromSeconds(15d);

        private IDoorEntity door;
        private UpdateTimer closeTimer;

        public void OnLoad(IDoorEntity owner)
        {
            door = owner;
            ExoLab729Puzzle.Door = owner;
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

    /// <summary>
    /// The datacube behind the door of the Exo-Lab 729 ("DATACUBE: Volatile Power"): reading it gives the achievements "Eldan Secret: Northern Wilds" (3474, "You learned the Eldan secret in
    /// Exo-Lab 729", object 18690, this creature) and "Eldan Data File - Extra Exo-Lab Information" (1019, "Locate the extra Eldan data cube in the Exo-Lab in Northern Wilds").
    /// </summary>
    /// <remarks>
    /// The video says that the secret comes with interacting with the datacube behind the locked door. The achievement of this kind (type 15, with a creature for object) is not handled by the
    /// engine, so it is given here.
    /// </remarks>
    [ScriptFilterCreatureId(18690)]
    public class ExoLab729DatacubeEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        private static readonly ushort[] AchievementIds = [3474, 1019];

        public void OnLoad(IWorldEntity owner)
        {
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            foreach (ushort achievementId in AchievementIds)
                if (!activator.AchievementManager.HasCompletedAchievement(achievementId))
                    activator.AchievementManager.GrantAchievement(achievementId);
        }
    }
}
