using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum DefensiveRollKinds { Attack, Save }

    /// <summary>The defender's chance to reroll a roll made against them, with the roll they keep once they have chosen.</summary>
    public sealed class DefensiveRollChoice
    {
        // The skill of the reaction that can replace the roll, with the name the reaction is spent and shown under.
        public readonly BaseAutomaticSkill ReactionSkill;
        public readonly string ReactionName;
        public readonly PlayerCharacter Source;
        public readonly PlayerCharacter Defender;
        public readonly DefensiveRollKinds RollKind;
        public readonly StrikeDegree Degree;
        public readonly int Natural;
        public readonly bool UsesFortune;
        public bool Completed;
        public int SelectedNatural;

        public DefensiveRollChoice(BaseAutomaticSkill ReactionSkill, PlayerCharacter Source, PlayerCharacter Defender, DefensiveRollKinds RollKind,
            StrikeDegree Degree, int Natural, bool UsesFortune)
        {
            this.ReactionSkill = ReactionSkill;
            ReactionName = ReactionSkill.Description;
            this.Source = Source;
            this.Defender = Defender;
            this.RollKind = RollKind;
            this.Degree = Degree;
            this.Natural = Natural;
            this.UsesFortune = UsesFortune;
        }
    }
}
