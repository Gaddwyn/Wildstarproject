using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Network.World.Message.Static;
using NexusForever.Game.Static.Spell;

namespace NexusForever.Game.Abstract.Prerequisite
{
    public interface IPrerequisiteParameters
    {
        public CastResult? CastResult { get; set; }
        public IUnitEntity Target { get; set; }
        public ushort? TaxiNode { get; set; }

        /// <summary>
        /// Spell that is applying the effect the prerequisite is the condition of, if any.
        /// </summary>
        public ISpell Spell { get; set; }
    }
}
