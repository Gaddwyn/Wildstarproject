using NexusForever.Game.Abstract.CSI;
using NexusForever.Game.Abstract.Spell.Info;
using NexusForever.Network.World.Entity;

namespace NexusForever.Game.Abstract.Spell
{
    public interface ISpellParameters
    {
        ICharacterSpell CharacterSpell { get; set; }
        ISpellInfo SpellInfo { get; set; }
        ISpellInfo ParentSpellInfo { get; set; }
        ISpellInfo RootSpellInfo { get; set; }
        bool UserInitiatedSpellCast { get; set; }
        uint PrimaryTargetId { get; set; }
        Position TargetPosition { get; set; }

        /// <summary>
        /// Invoked once when the spell starts to execute, that is when the cast went through (an item takes its charge here).
        /// </summary>
        Action<ISpellParameters> ExecuteAction { get; set; }

        /// <summary>
        /// Where the area of the spell is when the player threw it at the ground (a <see cref="SpellTargetMechanicType.PositionalAoe"/> spell), set when the spell is cast.
        /// </summary>
        System.Numerics.Vector3? AoeOrigin { get; set; }
        uint PositionalUnitId { get; set; }
        ushort? TaxiNode { get; set; }
        ulong SpellCost { get; set; }
        uint ThresholdValue { get; set; }
        bool IsProxy { get; set; }
        bool ForceCancelOnly { get; set; }
        IClientSideInteraction ClientSideInteraction { get; set; }
        Action<ISpellParameters> CompleteAction { get; set; }
        int CastTimeOverride { get; set; }
        double CooldownOverride { get; set; }

        /// <summary>
        /// Whether the telegraphs of the spell cover the units around the caster and not only the caster, when the client data marks them "Self" only.
        /// </summary>
        bool TelegraphHitsOthers { get; set; }
    }
}