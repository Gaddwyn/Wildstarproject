using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Prerequisite;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Prerequisite
{
    /// <summary>
    /// Evaluates the caster prerequisites of the spell effects of creatures that are made of the <see cref="PrerequisiteType.CreatureDifficulty"/> check only.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The prerequisite manager works with players only, so the caster prerequisites of the effects of creatures were never evaluated. That is a problem for the
    /// auto attacks of the creatures: each one has two damage effects, "Brutality 0.55 + AssaultPower 0.55" for the prerequisite 30526 (creature difficulty
    /// less than 6) and "0.8 + 0.8" for the prerequisite 30527 (greater than 7), and both were applied to every hit (1.35 instead of 0.55 or 0.8).
    /// </para>
    /// <para>
    /// The value that is compared is the id of the Creature2Difficulty of the creature (1 Fodder, 2 Minion, 3 Grunt, 4 Challenger, 5 Superior, 6 Prime, 7 to 12
    /// the same ranks for a group, 13 to 24 for the raids): a creature of the first ranks hits with the small coefficient, a group or raid one with the large one.
    /// </para>
    /// <para>
    /// TODO: the ids 6 (Prime) and 7 (Group Fodder) are in neither of the two comparisons of the client data (less than 6, greater than 7): a creature of these
    /// ranks would not hit at all. They are given the variant of the side they are closest to (6 the small one, 7 the large one), which is a guess.
    /// The prerequisites with any other type of check are still not evaluated for creatures (no change).
    /// </para>
    /// </remarks>
    public static class CreatureDifficultyPrerequisite
    {
        public static bool Meets(IWorldEntity caster, uint prerequisiteId)
        {
            uint difficultyId = caster.CreatureInfo?.Entry.Creature2DifficultyId ?? 0u;
            if (difficultyId == 0u)
                return true;

            PrerequisiteEntry entry = GameTableManager.Instance.Prerequisite.GetEntry(prerequisiteId);
            if (entry == null)
                return true;

            bool any = false;
            bool anyMet = false;
            bool allMet = true;
            for (int i = 0; i < entry.PrerequisiteTypeId.Length; i++)
            {
                PrerequisiteType type = entry.PrerequisiteTypeId[i];
                if (type == PrerequisiteType.None)
                    continue;

                // anything else than the difficulty is left as it was: not evaluated
                if (type != PrerequisiteType.CreatureDifficulty)
                    return true;

                // the gap of the client data: see the remarks
                uint compared = difficultyId switch
                {
                    6u => 5u,
                    7u => 8u,
                    _ => difficultyId
                };

                bool met = Compare(entry.PrerequisiteComparisonId[i], compared, entry.ObjectId[i]);
                any = true;
                anyMet |= met;
                allMet &= met;
            }

            if (!any)
                return true;

            return entry.Flags == EvaluationMode.EvaluateOR ? anyMet : allMet;
        }

        private static bool Compare(PrerequisiteComparison comparison, uint left, uint right)
        {
            return comparison switch
            {
                PrerequisiteComparison.Equal              => left == right,
                PrerequisiteComparison.NotEqual           => left != right,
                PrerequisiteComparison.GreaterThan        => left > right,
                PrerequisiteComparison.GreaterThanOrEqual => left >= right,
                PrerequisiteComparison.LessThan           => left < right,
                PrerequisiteComparison.LessThanOrEqual    => left <= right,
                _                                         => true
            };
        }
    }
}
