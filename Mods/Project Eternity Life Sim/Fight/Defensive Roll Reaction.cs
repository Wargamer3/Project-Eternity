using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Own is a roll a creature makes itself and fails, an attack roll or a check.
    public enum DefensiveRollKinds { Attack, Save, Own }

    /// <summary>
    /// The defender's chance to reroll a roll made against them, or a creature's chance to reroll its own failed roll, with the roll they keep once they have chosen.
    /// </summary>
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
        // The moment the reaction acts at, and what triggered it.
        public readonly string MomentRequirementName;
        public readonly ReactionTrigger Trigger;
        // The saving throw rolled again. Null for an attack or a check.
        public readonly DefensiveSave Save;
        public bool Completed;
        // The reaction was used: the roll had its fortune, whichever natural it keeps.
        public bool IsRerolled;
        public int SelectedNatural;
        // The circumstance bonus the reaction gives the natural it keeps, 0 when that is the first one.
        public int CircumstanceBonus;
        // The number the reaction makes the roll count as, with the proficiency bonus alone. 0 for one that rolls again.
        public int SureNatural;
        // The status bonus the reaction gives the save it rolls again, 0 for none.
        public int StatusBonus;
        // The critical failure is only a failure, without another roll.
        public bool SoftensCriticalFailure;
        // The Strike whose attack roll failed, for a reaction that changes what a failure does. Null for another roll.
        public StrikeRoll FailedStrike;

        public DefensiveRollChoice(CharacterReaction Reaction, PlayerCharacter Source, PlayerCharacter Defender, DefensiveRollKinds RollKind,
            StrikeDegree Degree, int Natural, bool UsesFortune, string MomentRequirementName, ReactionTrigger Trigger, DefensiveSave Save)
        {
            this.MomentRequirementName = MomentRequirementName;
            this.Trigger = Trigger;
            this.Save = Save;
            this.Reaction = Reaction;
            ReactionName = Reaction.ReactionName;
            this.Source = Source;
            this.Defender = Defender;
            this.RollKind = RollKind;
            this.Degree = Degree;
            this.Natural = Natural;
            this.UsesFortune = UsesFortune;
        }

        // What the status bonus of the reaction adds to a check: only the best status bonus counts.
        public int GetAddedStatusBonus(PlayerCharacter RollingCreature, string RollName)
        {
            return Math.Max(0, StatusBonus - RollingCreature.ActiveSpells.GetBonus("Status", RollName));
        }
    }
}
