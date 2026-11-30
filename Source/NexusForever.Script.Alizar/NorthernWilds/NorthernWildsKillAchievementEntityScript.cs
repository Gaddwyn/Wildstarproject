using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.GameTable;
using NexusForever.Script.Template;
using NexusForever.Script.Template.AI;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The creatures of the Northern Wilds whose kill is an achievement that the client data does not link to them (the achievements are script ones, or of a type that the engine does not
    /// handle): the Skeech Frostlord of the Coldburrow Cavern (11917, "Slay Frosty" 3488) and the Coldburrow Xenobreeder (36884, "Xeno Evil" 3475, "retrieve her head": the video says that
    /// defeating her gives it). The Dominion Ultrabot of Camp Icefury ("Warbot Wrangler" 1296) has its own script, <see cref="DominionUltrabotEntityScript"/>, that also hides it in the forest.
    /// </summary>
    /// <remarks>
    /// The generic combat AI of ordinary creatures, as they had before (they idle-wander around their spawn point), and the achievement for each player of the threat list when they die.
    /// </remarks>
    [ScriptFilterCreatureId(11917, 36884)]
    public class NorthernWildsKillAchievementEntityScript : CombatAI, IUnitScript
    {
        private static readonly Dictionary<uint /*creature*/, ushort /*achievement*/> Achievements = new()
        {
            { 11917u, 3488 },
            { 36884u, 3475 }
        };

        protected override bool CanWander => true;

        public NorthernWildsKillAchievementEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            IGameTableManager gameTableManager,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager,
            IAssetManager assetManager)
            : base(spellParametersFactory, gameTableManager, eventFactory, eventManager, assetManager)
        {
        }

        public void OnKillReward(IPlayer player)
        {
            if (Achievements.TryGetValue(entity.CreatureId, out ushort achievementId) && !player.AchievementManager.HasCompletedAchievement(achievementId))
                player.AchievementManager.GrantAchievement(achievementId);
        }
    }
}
