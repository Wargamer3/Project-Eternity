using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Distance and height of a Leap, a High Jump or a Long Jump, from the Athletics check of the jumper. Encounter Jump and Flying Kick both jump with these rules.
    /// </summary>
    public sealed class JumpRules : EncounterJump
    {
        private readonly EncounterJumpEffect.Jumps Jump;

        public JumpRules(EncounterJumpEffect.Jumps Jump)
            : base(Jump == EncounterJumpEffect.Jumps.HighJump || Jump == EncounterJumpEffect.Jumps.LongJump, Jump == EncounterJumpEffect.Jumps.LongJump, Jump != EncounterJumpEffect.Jumps.Leap)
        {
            this.Jump = Jump;
        }

        public override JumpOutcome GetOutcome(PlayerCharacter Character, bool Vertical, float RunUpFeet, int Natural)
        {
            int Speed = PracticeMath.LandSpeedFeet(Character);
            JumpModifiers Modifiers = Character.Combat.GetJumpModifiers();
            if (Jump == EncounterJumpEffect.Jumps.Leap)
            {
                return GetLeap(Character, Speed, Vertical, Modifiers, false, "lands.", Character.Combat.JumpDistanceBonusFeet);
            }

            bool High = Jump == EncounterJumpEffect.Jumps.HighJump || Jump == EncounterJumpEffect.Jumps.StandingHighJump;
            if (HasRunUp && RunUpFeet < 10f)
            {
                return GetLeap(Character, Speed, High, Modifiers, false, "automatically fails the check with a run-up under 10 feet.");
            }

            int Difficulty = 15 - Modifiers.DifficultyReduction;
            if (High)
            {
                Difficulty = 30 - Modifiers.DifficultyReduction;
            }

            // A status penalty to jumps alone, as on churning sand, doesn't add up with the status penalty already counted in the Athletics modifier.
            int JumpStatusPenalty = Math.Max(0, Character.Combat.StatusPenalty("Jump") - Character.Combat.GetAthleticsStatusPenalty());
            int Athletics = Character.Combat.GetAthleticsModifier() - Character.Combat.CircumstancePenalty("Athletics") - JumpStatusPenalty;
            int Total = Natural + Athletics;
            StrikeDegree Degree = PracticeMath.Degree(Natural, Athletics, 0, Difficulty);
            string Result = "rolls " + Total + " against DC " + Difficulty + " (" + Degree + ").";
            return new JumpOutcome(GetCheckedOutcome(Character, Speed, High, Modifiers, Total, Degree, Result), Degree);
        }

        // Where the jump lands once its Athletics check has the degree.
        private static JumpOutcome GetCheckedOutcome(PlayerCharacter Character, int Speed, bool High, JumpModifiers Modifiers, int Total, StrikeDegree Degree, string Result)
        {
            if (High)
            {
                switch (Degree)
                {
                    case StrikeDegree.CriticalSuccess:
                        return new JumpOutcome(10 + Character.Combat.LeapHorizontalBonusFeet, 8 + Modifiers.VerticalFeet + Character.Combat.JumpDistanceBonusFeet, false, Result);

                    case StrikeDegree.Success:
                        return new JumpOutcome(5 + Character.Combat.LeapHorizontalBonusFeet, 5 + Modifiers.VerticalFeet + Character.Combat.JumpDistanceBonusFeet, false, Result);

                    case StrikeDegree.CriticalFailure:
                        return new JumpOutcome(0, 0, true, Result);

                    default:
                        return GetLeap(Character, Speed, true, Modifiers, false, Result);
                }
            }

            if (Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess)
            {
                int Distance = Math.Max(0, Total / 5 * 5) + Modifiers.HorizontalFeet + Character.Combat.LeapHorizontalBonusFeet;

                return new JumpOutcome(Math.Min(Speed, Distance) + Character.Combat.JumpDistanceBonusFeet, 0, false, Result);
            }

            return GetLeap(Character, Speed, false, Modifiers, Degree == StrikeDegree.CriticalFailure, Result);
        }

        private static JumpOutcome GetLeap(PlayerCharacter Character, int Speed, bool Vertical, JumpModifiers Modifiers, bool FallProne, string Result, int DistanceBonus = 0)
        {
            int DistanceMultiplier = 1;
            if (Character.Combat.LeapsTwiceAsFar)
            {
                DistanceMultiplier = 2;
            }

            if (Vertical)
            {
                int Height = 3 + Modifiers.VerticalFeet + Character.Combat.LeapVerticalBonusFeet + DistanceBonus;
                return new JumpOutcome(5 + Character.Combat.LeapHorizontalBonusFeet, DistanceMultiplier * Height, FallProne, Result);
            }

            int BonusFeet = Modifiers.HorizontalFeet + Character.Combat.LeapHorizontalBonusFeet + DistanceBonus;
            if (Speed >= 30)
            {
                return new JumpOutcome(DistanceMultiplier * (15 + BonusFeet), 0, FallProne, Result);
            }

            if (Speed >= 15)
            {
                return new JumpOutcome(DistanceMultiplier * (10 + BonusFeet), 0, FallProne, Result);
            }

            return new JumpOutcome(0, 0, FallProne, Result);
        }
    }
}
