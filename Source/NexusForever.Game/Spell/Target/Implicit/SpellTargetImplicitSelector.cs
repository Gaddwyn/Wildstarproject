using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map.Search;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Game.Abstract.Spell.Target.Implicit;

namespace NexusForever.Game.Spell.Target.Implicit
{
    public class SpellTargetImplicitSelector : ISpellTargetImplicitSelector
    {
        private IUnitEntity caster;
        private Vector3 initialPosition;
        private ISpellInfo info;
        private uint thrownAreaUnitId;

        #region Dependency Injection

        private readonly ISearchCheckSpellTargetImplicit searchCheck;

        public SpellTargetImplicitSelector(
            ISearchCheckSpellTargetImplicit searchCheck)
        {
            this.searchCheck = searchCheck;
        }

        #endregion

        public void Initialise(IUnitEntity caster, ISpellParameters parameters)
        {
            if (this.caster != null)
                throw new InvalidOperationException();

            this.caster = caster;
            info = parameters.SpellInfo;

            initialPosition = parameters.AoeOrigin ?? caster.Position;

            // the creature of the area of a thrown spell is not one of its targets
            if (parameters.AoeOrigin != null)
                thrownAreaUnitId = parameters.PositionalUnitId;
            if (parameters.PositionalUnitId > 0)
            {
                // the unit of the area of a thrown spell may not be in sight of the caster yet, the area is where the spell was thrown
                IWorldEntity positionalUnit = caster.GetVisible<IWorldEntity>(parameters.PositionalUnitId);
                if (positionalUnit == null && parameters.AoeOrigin == null)
                    throw new InvalidOperationException();

                initialPosition = positionalUnit?.Position ?? initialPosition;
            }

            searchCheck.Initialise(caster, initialPosition, info.Entry.TargetMaxRange, info.BaseInfo.TargetMechanics.Flags);
        }

        public void SelectTargets(List<ISpellTargetImplicit> implicitTargets)
        {
            // TODO: Use Target Type to calculate positions
            // the distance is the one of the area (the constraints of the grenades are 10 m around the point where they land): measured from the caster, a grenade thrown 30 m away
            // hit nothing. It is the caster for the other spells, as their area is the caster's
            foreach (IUnitEntity target in caster.Map.Search(initialPosition, info.Entry.TargetMaxRange, searchCheck))
            {
                if (thrownAreaUnitId != 0u && target.Guid == thrownAreaUnitId)
                    continue;

                implicitTargets.Add(new SpellTargetImplicit(target, Vector3.Distance(initialPosition, target.Position)));
            }
        }
    }
}
