namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A check a creature rolled in a fight, an attack roll, a Perception check or a skill check, while the other creatures are asked about its result (Check Result),
    /// as one that mocks a creature's critical failure.
    /// </summary>
    public sealed class CheckEvent
    {
        public enum CheckKinds : byte { Attack, Perception, Skill }

        public readonly PlayerCharacter Creature;
        public readonly CheckKinds Kind;
        // The skill of a skill check, as Athletics. Empty for an attack roll or a Perception check.
        public readonly string SkillName;
        // The degree of the check; against several DCs, as a Stealth check against each observer, the worst of them.
        public readonly StrikeDegree Degree;
        // Against several DCs, the best of its degrees. The same as the degree for a check against one.
        public StrikeDegree BestDegree;
        // The action the check is for when it is one against a creature, as Trip. Empty for another check.
        public readonly string ActionName;
        // For a check against a creature, whether that creature was off-guard as it was made.
        public bool WasOpponentOffGuard;
        // The creature the check is against. Null for a check against no creature, as one to keep its balance.
        public PlayerCharacter Opponent;
        // The DC of a check against one DC, for a feat that knows whether it would change the result. 0 when it isn't told.
        public int DifficultyClass;
        // The d20 of that check, its bonuses and its penalties.
        public int Natural;
        public int Bonus;
        public int Penalty;

        public CheckEvent(PlayerCharacter Creature, CheckKinds Kind, string SkillName, StrikeDegree Degree)
            : this(Creature, Kind, SkillName, Degree, string.Empty)
        {
        }

        public CheckEvent(PlayerCharacter Creature, CheckKinds Kind, string SkillName, StrikeDegree Degree, string ActionName)
        {
            this.ActionName = ActionName;
            this.Creature = Creature;
            this.Kind = Kind;
            this.SkillName = SkillName;
            this.Degree = Degree;
            BestDegree = Degree;
        }

        // The name the conditions give the roll, as their misfortune does: Attack, Perception, or the skill's name.
        public static string GetRollName(CheckKinds Kind, string SkillName)
        {
            switch (Kind)
            {
                case CheckKinds.Attack:
                    return "Attack";

                case CheckKinds.Perception:
                    return "Perception";

                default:
                    return SkillName;
            }
        }
    }
}
