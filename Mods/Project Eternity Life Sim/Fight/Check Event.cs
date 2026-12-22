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

        public CheckEvent(PlayerCharacter Creature, CheckKinds Kind, string SkillName, StrikeDegree Degree)
        {
            this.Creature = Creature;
            this.Kind = Kind;
            this.SkillName = SkillName;
            this.Degree = Degree;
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
