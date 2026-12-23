using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The save the target of a spell attack attempts once the attack got a degree, as a critical hit that can knock it down.
    // Gathered from the effects of the Spell Cast moment.
    public sealed class SpellAttackSave
    {
        // The degrees of the attack, separated by |, that ask for the save.
        public readonly string When;
        public readonly string Save;
        public readonly int DifficultyClass;
        public readonly List<RollCondition> ListCondition;

        public SpellAttackSave(string When, string Save, int DifficultyClass, RollCondition GivenCondition)
        {
            this.When = When;
            this.Save = Save;
            this.DifficultyClass = DifficultyClass;
            ListCondition = new List<RollCondition>();
            ListCondition.Add(GivenCondition);
        }
    }
}
