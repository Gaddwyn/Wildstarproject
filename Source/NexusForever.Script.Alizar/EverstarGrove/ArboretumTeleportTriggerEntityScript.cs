using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Trigger;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Event;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Walk-through teleport trigger linking Mystwood Forest to the Exo-Lab 71: The Arboretum pocket zone.
    /// The two are not geographically contiguous (the Arboretum sits ~180 units lower, an underground lab),
    /// so walking through the "holo" gate visual needs an actual same-map relocate rather than the earlier
    /// same-position transition hack in EverstarGroveMapScript's OnEnterZone. Coordinates confirmed live
    /// in-game by the user standing at each side of the gate.
    /// </summary>
    /// <remarks>
    /// Teleport VFX: Spell4Id 83792 ("Teleport", Spell4BaseId 59034) is a self-cast Fluff (pure client-side
    /// animation cue, no server gameplay logic - see SpellEffectHandler.HandleEffectFluff) + a brief 1.65s
    /// move/mount speed modifier, which then Proxy-casts into 83793 (Spell4BaseId 59035, another bare Fluff,
    /// 4.333s) for the arrival/materialize animation. Confirmed via Spell4Effects dump that neither leg has a
    /// real SpellEffectType.Teleport, Damage, or Dispel effect - unlike the earlier "Dematerialize" (41539)
    /// false lead, this pair is genuinely cosmetic-only, matching the same generic "Teleport" spell chain used
    /// by real in-game teleport pads elsewhere (eg. Spell4BaseId 62245-62249).
    ///
    /// The departure cast plays immediately on trigger, and the actual position teleport (+ EnterZone objective)
    /// is deliberately delayed - casting it only after TeleportTo (as originally implemented) meant the client's
    /// own loading screen/"New Zone" banner covered the whole animation, making it invisible.
    /// </remarks>
    public abstract class ArboretumTeleportTriggerEntityScript : IGridEntityScript, IOwnedScript<IGridTriggerEntity>
    {
        private const uint TeleportVisualSpell4Id = 83792;

        // the departure half of the animation (83792, ~1.65s) should finish playing at the OLD location before
        // the position change happens, so the recomposition/materialize half (83793, proxied automatically)
        // plays out AFTER arrival at the destination instead of prematurely starting at the departure point.
        private static readonly TimeSpan TeleportDelay = TimeSpan.FromSeconds(1);

        // each trigger's destination lands the player inside the OTHER trigger's own range, so without a
        // debounce the two would ping-pong the player back and forth indefinitely the instant they arrive.
        // Static and shared across both concrete triggers below (not per-instance) since either one landing
        // a player inside the other's range needs to see this same cooldown.
        private static readonly Dictionary<uint, DateTime> lastTeleport = new();
        private static readonly TimeSpan cooldown = TimeSpan.FromSeconds(3);

        private readonly IFactory<ISpellParameters> spellParametersFactory;
        private readonly IScriptEventFactory eventFactory;
        private readonly IScriptEventManager eventManager;

        protected ArboretumTeleportTriggerEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager)
        {
            this.spellParametersFactory = spellParametersFactory;
            this.eventFactory           = eventFactory;
            this.eventManager           = eventManager;
        }

        protected abstract Vector3 Destination { get; }

        public void Update(double lastTick)
        {
            eventManager.Update(lastTick);
        }

        public void OnEnterRange(IGridEntity entity)
        {
            if (entity is not IPlayer player)
                return;

            if (!player.CanTeleport())
                return;

            DateTime now = DateTime.UtcNow;
            if (lastTeleport.TryGetValue(player.Guid, out DateTime last) && now - last < cooldown)
                return;
            lastTeleport[player.Guid] = now;

            try
            {
                // self-cast only - PrimaryTargetId must stay unset here, setting it to the player's own guid
                // triggers a Caster.GetVisible() self-lookup that NREs (confirmed live) - purely cosmetic, so
                // never let a failure here block the teleport below.
                player.CastSpell(TeleportVisualSpell4Id, spellParametersFactory.Resolve());
            }
            catch
            {
            }

            IActionScriptEvent teleportEvent = eventFactory.CreateEvent<IActionScriptEvent>();
            teleportEvent.Initialise(() => Teleport(player));
            eventManager.EnqueueEvent(TeleportDelay, teleportEvent);
        }

        private void Teleport(IPlayer player)
        {
            if (!player.CanTeleport())
                return;

            // TeleportToLocal has now failed to reliably move the player for a jump this size on two separate
            // occasions: originally (even after fixing the missing MovementManager.SetPosition call, see
            // Player.cs), and again after a later, unrelated fix in BaseMap.ProcessGridActions that seemed like
            // a plausible root cause (one broken queued grid action elsewhere on the map used to abort the whole
            // batch for that tick, silently starving this same-map Relocate too) - confirmed live both times:
            // the player never actually leaves the trigger's range, so it just keeps re-firing on cooldown
            // instead of ever reaching the other side. Back to TeleportTo (full ServerChangeWorld/remove-readd
            // cycle) as the only pathway proven to actually work for this jump - the client re-showing its
            // "Welcome to WildStar" overview panel on every crossing is an accepted cosmetic trade-off, not
            // something fixable server-side. Do not retry TeleportToLocal here again without a new, concrete
            // reason to believe the underlying cause has changed.
            player.TeleportTo((ushort)player.Map.Entry.Id, Destination.X, Destination.Y, Destination.Z);

            OnTeleported(player);
        }

        /// <summary>
        /// Invoked after the player has been teleported. Deliberately empty by default.
        /// </summary>
        protected virtual void OnTeleported(IPlayer player)
        {
        }
    }

    [ScriptFilterOwnerId(990001)]
    public class ArboretumEntranceTriggerEntityScript : ArboretumTeleportTriggerEntityScript
    {
        // Exo-Lab 71's own WorldZone (1477) never gets assigned by the normal position-based
        // WorldEntity.UpdateZone -> Map.File.GetWorldAreaId geometry lookup at this destination - the raw
        // terrain data for this whole underground footprint is tagged only for the surface zones above it
        // (1415/1416), with zero 1477 coverage anywhere (confirmed via direct Eastern.nfmap inspection). This
        // is now handled generically by WorldZoneOverride, consulted by every WorldEntity.UpdateZone call (both
        // OnAddToMap and OnRelocate), so no manual per-script SetZone call is needed here any more - arriving on
        // this map at any position within the pocket now resolves the correct zone on its own, the same way
        // normal zone transitions do everywhere else in the game.

        public ArboretumEntranceTriggerEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager)
            : base(spellParametersFactory, eventFactory, eventManager)
        {
        }

        // Mystwood Forest side -> lands inside the Arboretum
        protected override Vector3 Destination => new(-241.87196f, -1119.0529f, -3012.3289f);
    }

    [ScriptFilterOwnerId(990002)]
    public class ArboretumExitTriggerEntityScript : ArboretumTeleportTriggerEntityScript
    {
        public ArboretumExitTriggerEntityScript(
            IFactory<ISpellParameters> spellParametersFactory,
            IScriptEventFactory eventFactory,
            IScriptEventManager eventManager)
            : base(spellParametersFactory, eventFactory, eventManager)
        {
        }

        // Arboretum side -> lands back in Mystwood Forest
        protected override Vector3 Destination => new(-210.72809f, -937.5913f, -3012.7011f);
    }
}
