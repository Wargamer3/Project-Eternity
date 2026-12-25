namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The names the rolls of a creature go by in the content: Attack, which includes Spell Attack, Perception, the saves, which Save includes, and the skills, which
    // Skill includes.
    public static class RollNames
    {
        public const string Attack = "Attack";
        public const string SpellAttack = "Spell Attack";
        public const string Perception = "Perception";
        public const string Save = "Save";
        public const string Skill = "Skill";
        public const string Initiative = "Initiative";
        // The Athletics checks of attacks, as a Trip, and those to Escape: a bonus to them alone adds to the ones for every Athletics check.
        public const string AthleticsAttack = "Athletics Attack";
        public const string Escape = "Escape";
        public const string RecallKnowledge = "Recall Knowledge";
        // Those of one action alone.
        public const string Disarm = "Disarm";
        public const string Shove = "Shove";
        public const string Trip = "Trip";
        public const string Feint = "Feint";
        public const string Grapple = "Grapple";
        // The Perception DC against a Feint only.
        public const string FeintDefense = "Feint DC";

        // True for a check or a DC of what a creature does, not for what it defends with nor for an attribute, whose penalty also lowers damage.
        public static bool IsOfAction(string RollName)
        {
            return RollName != "AC" && GetGroup(RollName) != Save && !BattleCondition.IsAttribute(RollName);
        }

        // True when the list, separated by commas, has the roll or the group it belongs to.
        public static bool Includes(string Rolls, string RollName)
        {
            return BattleCondition.Listed(Rolls, RollName) || BattleCondition.Listed(Rolls, GetGroup(RollName));
        }

        public static string GetGroup(string RollName)
        {
            switch (RollName)
            {
                case Attack:
                case SpellAttack:
                    return Attack;

                case Perception:
                    return Perception;

                case "Fortitude":
                case "Reflex":
                case "Will":
                    return Save;

                default:
                    return Skill;
            }
        }
    }
}
