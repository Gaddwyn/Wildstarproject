using System.Numerics;
using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Target;
using NexusForever.Game.Abstract.Spell.Validator;
using NexusForever.Game.Spell.Event;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Spell.Type
{
    public class SpellNormal : Spell
    {
        public override CastMethod CastMethod => CastMethod.Normal;

        #region Dependency Injection

        // how long the creature of the area of a thrown spell stays once the spell is executed: the explosion of the Frag Grenade (Explosion_BuckshotBubble) lasts 1.7 s
        private const double AoeUnitLifetime = 2d;

        // spells that explode like another one, on request of the user: the Stun Grenade 60832 shows the explosion of the Frag Grenade 60793 where it lands (its own visual, a blue
        // splash on each foe it hits, comes with the foes)
        private static readonly Dictionary<uint, uint> ExplosionVisualSpells = new()
        {
            { 60832u, 60793u }
        };

        private readonly ILogger<SpellNormal> log;
        private readonly ICreatureInfoManager creatureInfoManager;

        public SpellNormal(
            ILogger<SpellNormal> log,
            ISpellTargetInfoCollection spellTargetInfoCollection,
            IGlobalSpellManager globalSpellManager,
            ICastResultValidatorManager castResultValidatorManager,
            IDisableManager disableManager,
            ICreatureInfoManager creatureInfoManager)
            : base(log, spellTargetInfoCollection, globalSpellManager, castResultValidatorManager, disableManager)
        {
            this.log                 = log;
            this.creatureInfoManager = creatureInfoManager;
        }

        #endregion

        public override bool Cast()
        {
            if (!base.Cast())
                return false;

            uint castTime = Parameters.CastTimeOverride > -1 ? (uint)Parameters.CastTimeOverride : Parameters.SpellInfo.Entry.CastTime;

            // a spell thrown at the ground (the grenades): the creature of its area is where it goes, the client puts the visuals of the explicit target on it
            if (Parameters.AoeOrigin != null && Parameters.SpellInfo.BaseInfo.Entry.Creature2IdPositionalAoe > 0)
            {
                ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(Parameters.SpellInfo.BaseInfo.Entry.Creature2IdPositionalAoe);
                if (creatureInfo != null)
                {
                    Vector3 origin = Parameters.AoeOrigin.Value;
                    Caster.SummonFactory.Summon(creatureInfo, origin, Caster.Rotation, (IBaseMap map, uint guid, Vector3 vector) =>
                    {
                        Parameters.PositionalUnitId = guid;

                        events.EnqueueEvent(new SpellEvent(castTime / 1000d, () =>
                        {
                            Execute();

                            uint proxyCastingId = ExplosionVisualSpells.TryGetValue(Parameters.SpellInfo.Entry.Id, out uint explosionSpell4Id)
                                ? SendVisualProxy(explosionSpell4Id)
                                : 0u;

                            // the spell, and so the unit, lasts until the explosion is over
                            events.EnqueueEvent(new SpellEvent(AoeUnitLifetime, () => SendVisualProxyFinish(proxyCastingId)));
                        }));

                        status = SpellStatus.Casting;
                        log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} has started casting.");
                    });

                    return true;
                }
            }

            events.EnqueueEvent(new SpellEvent(castTime / 1000d, () => { Execute(); })); // enqueue spell to be executed after cast time

            status = SpellStatus.Casting;
            log.LogTrace($"Spell {Parameters.SpellInfo.Entry.Id} has started casting.");
            return true;
        }

        protected override bool _IsCasting()
        {
            return base._IsCasting() && status == SpellStatus.Casting;
        }
    }
}
