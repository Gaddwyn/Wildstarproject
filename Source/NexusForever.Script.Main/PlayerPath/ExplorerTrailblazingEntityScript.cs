using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;
using NexusForever.Shared.Game;
using Path = NexusForever.Game.Static.PlayerPath.Path;

namespace NexusForever.Script.Main.PlayerPath
{
    /// <summary>
    /// The red "Explorer Trailblazing" flags of the world (creature 47945): an Explorer that runs through one gets the "Explorer Trailblazing" buff, the flag is
    /// gone for them for good and red arrows show where the nearest flag that they have not taken is.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What the flags do comes from a video of the Explorer missions of the Everstar Grove (CutenessDoom, "Wildstar Tutorial - Everstar Grove - Explorer
    /// Missions (Exile)"): "only players with the Explorer path active can see or activate these. Running through any flag will grant a 10 second chunk
    /// called Explorer Trailblazing which increases run speed by 30% and mount speed by 15%. This buff can stack up to five times and refreshes", and from
    /// what the player that tested them told: the flag is a red hologram under the orange icon that goes away for good once the Explorer went through it,
    /// and red arrows show where the nearest flag is. The buff is Spell4 46279 "PathExplorer Trailblazing - x5 Stackable Runspeed Travel Buff" (10 seconds,
    /// +30% and +15%, stack cap five), see SpellEffectUnitPropertyModifierHandler for the stacking.
    /// </para>
    /// <para>
    /// The flags are placed by the sniffed world data of every zone, the client data does not say what triggers them or from how far. The orange icon is
    /// the beacon that the client attaches to the creature, the hologram is its model (display info 27001, the red goal flag of the Explorer path).
    /// TODO: <see cref="TriggerRange"/>, and what the arrows are (the "Path Indicator" creature 20009 with the red Explorer arrow model, how many, how far
    /// apart, for how long) are guesses, not compared to retail.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(47945)]
    public class ExplorerTrailblazingEntityScript : IWorldEntityScript, ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        private const uint TrailblazingSpell4Id = 46279u;

        // "Path Indicator", displayed with the red Explorer arrow model
        private const uint ArrowCreatureId = 20009u;

        // a flag stands next to the path, running by it is enough
        private const float TriggerRange = 4f;

        // one arrow, where the flag was, towards the nearest one that was not taken (the player that tested the flags said that one is enough)
        private const int ArrowCount           = 1;
        private const float ArrowSpacing       = 0f;
        private const float ArrowHeight        = 1.5f;
        private const float MaxArrowTargetDistance = 400f;

        // every flag of the world, to find the nearest one
        private static readonly List<IWorldEntity> Flags = [];

        private readonly IFactory<ISpellParameters> spellParametersFactory;
        private readonly ICreatureInfoManager creatureInfoManager;

        private IWorldEntity entity;

        public ExplorerTrailblazingEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            ICreatureInfoManager creatureInfoManager)
        {
            this.spellParametersFactory = spellParametersFactory;
            this.creatureInfoManager    = creatureInfoManager;
        }

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
            entity.SetInRangeCheck(TriggerRange);
        }

        public void OnAddToMap(IBaseMap map)
        {
            Flags.Add(entity);
        }

        public void OnRemoveFromMap(IBaseMap map)
        {
            Flags.Remove(entity);
        }

        /// <summary>
        /// Determines whether the specified <see cref="IGridEntity"/> can see this entity: only the players of the Explorer path see the flags.
        /// </summary>
        public bool CanSeeMe(IGridEntity gridEntity)
        {
            return gridEntity is not IPlayer player || player.Path == Path.Explorer;
        }

        public void OnEnterRange(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player || player.IsLoading || player.Path != Path.Explorer)
                return;

            // taken already, the flag is only still around for the tick it takes to remove it from the sight of the player
            if (player.DiscoveryManager.HasUncovered(entity))
                return;

            player.DiscoveryManager.Uncover(entity);
            player.VisibilityUpdate();

            // not a cast of the player, the buff is applied to the caster and starts at once
            ISpellParameters spellParameters = spellParametersFactory.Resolve();
            spellParameters.PrimaryTargetId = player.Guid;
            player.CastSpell(TrailblazingSpell4Id, spellParameters);

            PointToNearestFlag(player);
        }

        /// <summary>
        /// Show the player, with red arrows that only they see, where the nearest flag that they did not take is.
        /// </summary>
        private void PointToNearestFlag(IPlayer player)
        {
            IWorldEntity nearest = null;
            float nearestDistance = MaxArrowTargetDistance;

            foreach (IWorldEntity flag in Flags)
            {
                if (flag == entity || flag.Map != entity.Map || player.DiscoveryManager.HasUncovered(flag))
                    continue;

                float distance = Vector2.Distance(new Vector2(flag.Position.X, flag.Position.Z), new Vector2(entity.Position.X, entity.Position.Z));
                if (distance < nearestDistance)
                {
                    nearest         = flag;
                    nearestDistance = distance;
                }
            }

            if (nearest == null)
                return;

            ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(ArrowCreatureId);
            if (creatureInfo == null)
                return;

            // facing the flag, in the convention of the rotation of entities
            var rotation = new Vector3(entity.Position.GetAngle(nearest.Position), 0f, 0f);

            for (int i = 1; i <= ArrowCount; i++)
            {
                float fraction = MathF.Min(ArrowSpacing * i / MathF.Max(nearestDistance, 1f), 0.9f);
                Vector3 position = Vector3.Lerp(entity.Position, nearest.Position, fraction) + new Vector3(0f, ArrowHeight, 0f);

                IWorldEntity arrow = entity.SummonFactory.Summon(creatureInfo, position, rotation);
                TrailblazingArrowEntityScript.Show(arrow, player);
            }
        }
    }
}
