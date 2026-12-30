using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a spell attempts to counteract on its target, gathered from the effects of its Spell Cast moment: spell effects, or the effects imposing some conditions,
    // either one limited to effects with some traits, or afflictions. Several effects add to it, such as a heightened rank that adds conditions.
    public sealed class SpellCounteract
    {
        public bool CounteractsSpells;
        // Every effect the check counteracts ends, instead of the strongest one.
        public bool CounteractsEveryEffect;
        // How many effects end besides the strongest one.
        public int ExtraEffects;
        // Curse, Disease or Poison, separated by |. Empty for a spell that counteracts no affliction.
        public string AfflictionTypes;
        // The hours a counteracted affliction is held back for, before it comes back. 0 for one that is cured.
        public double AfflictionSuspensionHours;
        public readonly List<string> ListConditionName;
        public readonly List<string> ListTraitPath;
        // The check is an Athletics check of an attack rather than one of a spell, as a hold that forces a beast back into its own shape.
        public bool IsAthleticsAttack;
        // Only a Strike of the action that dealt precision damage counteracts, with a check of the class DC of its user, as a blade that cuts the threads of a spell.
        public bool FollowsSneakAttack;
        // Added to the rank of the spell for its counteract rank, such as a spell that counteracts as a spell 1 rank lower.
        public int RankOffset;
        // The check is rolled twice, and the better result counts.
        public bool RollsTwice;
        // It needs no check, and ends an effect of a lower rank than its own: what a failed check does.
        public bool EndsLowerRanks;
        // The last check it made counteracted something.
        public bool HasCounteracted;

        public SpellCounteract()
        {
            ListConditionName = new List<string>();
            ListTraitPath = new List<string>();
            AfflictionTypes = string.Empty;
        }

        public bool IsRequested()
        {
            return CounteractsSpells || ListConditionName.Count > 0 || AfflictionTypes.Length > 0;
        }

        public void Clear()
        {
            CounteractsSpells = false;
            CounteractsEveryEffect = false;
            ExtraEffects = 0;
            AfflictionTypes = string.Empty;
            AfflictionSuspensionHours = 0d;
            IsAthleticsAttack = false;
            FollowsSneakAttack = false;
            ListConditionName.Clear();
            ListTraitPath.Clear();
            RankOffset = 0;
            RollsTwice = false;
            HasCounteracted = false;
        }
    }
}
