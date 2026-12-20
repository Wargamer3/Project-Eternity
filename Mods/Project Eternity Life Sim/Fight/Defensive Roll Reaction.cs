using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum DefensiveRollKinds { Attack, Save }

    /// <summary>The defender's chance to reroll a roll made against them, with the roll they keep once they have chosen.</summary>
    public sealed class DefensiveRollChoice
    {
        // The reaction that can replace the roll, a skill of a trait or a reaction spell, with the name the reaction is spent and shown under.
        public readonly CharacterReaction Reaction;
        public readonly string ReactionName;
        public readonly PlayerCharacter Source;
        public readonly PlayerCharacter Defender;
        public readonly DefensiveRollKinds RollKind;
        public readonly StrikeDegree Degree;
        public readonly int Natural;
        public readonly bool UsesFortune;
        public bool Completed;
        public int SelectedNatural;

        public DefensiveRollChoice(CharacterReaction Reaction, PlayerCharacter Source, PlayerCharacter Defender, DefensiveRollKinds RollKind,
            StrikeDegree Degree, int Natural, bool UsesFortune)
        {
            this.Reaction = Reaction;
            ReactionName = Reaction.ReactionName;
            this.Source = Source;
            this.Defender = Defender;
            this.RollKind = RollKind;
            this.Degree = Degree;
            this.Natural = Natural;
            this.UsesFortune = UsesFortune;
        }
    }
}
