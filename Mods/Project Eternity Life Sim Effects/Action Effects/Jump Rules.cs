using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Distance and height of a Leap, a High Jump or a Long Jump, from the Athletics check of the jumper. Encounter Jump and Jump Strike both jump with these rules.
    /// </summary>
    public sealed class JumpRules : EncounterJump
    {
        private readonly EncounterJumpEffect.Jumps Jump;
        // A High Jump goes as high as a Long Jump goes far, and either one can be as long as so many times the Speed.
        private readonly bool JumpsFarther;
        private readonly int SpeedMultiplier;

        public JumpRules(EncounterJumpEffect.Jumps Jump)
            : this(Jump, false, 1)
        {
        }

        public JumpRules(EncounterJumpEffect.Jumps Jump, bool JumpsFarther, int SpeedMultiplier)
            : base(Jump == EncounterJumpEffect.Jumps.HighJump || Jump == EncounterJumpEffect.Jumps.LongJump, Jump == EncounterJumpEffect.Jumps.LongJump, Jump != EncounterJumpEffect.Jumps.Leap)
        {
            this.Jump = Jump;
            this.JumpsFarther = JumpsFarther;
            this.SpeedMultiplier = SpeedMultiplier;
        }

        public override JumpOutcome GetOutcome(PlayerCharacter Character, bool Vertical, float RunUpFeet, int Natural)
        {
            int Speed = PracticeMath.LandSpeedFeet(Character);
            JumpModifiers Modifiers = Character.Combat.GetJumpModifiers();
            if (Jump == EncounterJumpEffect.Jumps.Leap)
            {
                int SetLeapFeet = Math.Max(Character.ActiveSpells.GetLeapFeet(), Character.Combat.OwnLeapFeet);
                if (SetLeapFeet > 0)
                {
                    return new FixedLeap(SetLeapFeet).GetOutcome(Character, Vertical, RunUpFeet, Natural);
                }

                return GetLeap(Character, Speed, Vertical, Modifiers, false, "lands.", Character.Combat.JumpDistanceBonusFeet);
            }

            bool High = Jump == EncounterJumpEffect.Jumps.HighJump || Jump == EncounterJumpEffect.Jumps.StandingHighJump || Jump == EncounterJumpEffect.Jumps.WallHighJump;
            if (HasRunUp && RunUpFeet < 10f && !Character.Combat.JumpsWithoutRunUp)
            {
                return GetLeap(Character, Speed, High, Modifiers, false, "automatically fails the check with a run-up under 10 feet.");
            }

            int DifficultyReduction = Modifiers.DifficultyReduction + Character.Combat.JumpDifficultyReduction;
            int Difficulty = 15 - DifficultyReduction;
            if (High && !JumpsFarther)
            {
                Difficulty = 30 - DifficultyReduction;
            }

            // A status penalty to jumps alone, as on churning sand, doesn't add up with the status penalty already counted in the Athletics modifier.
            int JumpStatusPenalty = Math.Max(0, Character.Combat.StatusPenalty("Jump") - Character.Combat.GetAthleticsStatusPenalty());
            int Athletics = Character.Combat.GetAthleticsModifier() + Character.Combat.GetJumpHelpBonus() - Character.Combat.CircumstancePenalty("Athletics") - JumpStatusPenalty;
            // One that doesn't roll its jump knows how far it goes.
            if (Character.Combat.AssuredChecks.IsChosen("Athletics"))
            {
                Natural = AssuredChecks.TakenNatural;
                Athletics = Character.Combat.AssuredChecks.GetBonus("Athletics");
            }

            int Total = Natural + Athletics;
            StrikeDegree Degree = PracticeMath.Degree(Natural, Athletics, 0, Difficulty);
            string Result = "rolls " + Total + " against DC " + Difficulty + " (" + Degree + ").";
            if (JumpsFarther && Degree >= StrikeDegree.Success)
            {
                return new JumpOutcome(GetFartherJump(Character, Speed * SpeedMultiplier, High, Modifiers, Total, Result), Degree);
            }

            return new JumpOutcome(GetCheckedOutcome(Character, Speed, Speed * SpeedMultiplier, High, Modifiers, Total, Degree, Result), Degree);
        }

        // The distance of a Long Jump, up to the limit, forward or up.
        private static JumpOutcome GetFartherJump(PlayerCharacter Character, int LimitFeet, bool High, JumpModifiers Modifiers, int Total, string Result)
        {
            CharacterCombat Combat = Character.Combat;
            if (High)
            {
                int Height = Math.Min(LimitFeet, Total / 5 * 5 + Modifiers.VerticalFeet) + Combat.GetJumpSuccessBonusFeet(true);
                return new JumpOutcome(5 + Combat.LeapHorizontalBonusFeet, Height, false, Result);
            }

            int Distance = Total / 5 * 5 + Modifiers.HorizontalFeet + Combat.LeapHorizontalBonusFeet + Combat.LongJumpBonusFeet;
            return new JumpOutcome(Math.Min(LimitFeet, Distance * Combat.LongJumpMultiplier) + Combat.GetJumpSuccessBonusFeet(false), 0, false, Result);
        }

        // Where the jump lands once its Athletics check has the degree.
        // LimitFeet: the most a Long Jump goes, or a High Jump that goes as high.
        private static JumpOutcome GetCheckedOutcome(PlayerCharacter Character, int Speed, int LimitFeet, bool High, JumpModifiers Modifiers, int Total, StrikeDegree Degree, string Result)
        {
            if (High && Character.Combat.HighJumpsAsFar && Degree >= StrikeDegree.Success)
            {
                return GetFartherJump(Character, LimitFeet, true, Modifiers, Total, Result);
            }

            if (High)
            {
                switch (Degree)
                {
                    case StrikeDegree.CriticalSuccess:
                        return new JumpOutcome(10 + Character.Combat.LeapHorizontalBonusFeet, 8 + Modifiers.VerticalFeet + Character.Combat.GetJumpSuccessBonusFeet(true), false, Result);

                    case StrikeDegree.Success:
                        return new JumpOutcome(5 + Character.Combat.LeapHorizontalBonusFeet, 5 + Modifiers.VerticalFeet + Character.Combat.GetJumpSuccessBonusFeet(true), false, Result);

                    case StrikeDegree.CriticalFailure:
                        return new JumpOutcome(0, 0, true, Result);

                    default:
                        return GetLeap(Character, Speed, true, Modifiers, false, Result);
                }
            }

            if (Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess)
            {
                int Distance = Math.Max(0, Total / 5 * 5) + Modifiers.HorizontalFeet + Character.Combat.LeapHorizontalBonusFeet + Character.Combat.LongJumpBonusFeet;

                return new JumpOutcome(Math.Min(LimitFeet, Distance * Character.Combat.LongJumpMultiplier) + Character.Combat.GetJumpSuccessBonusFeet(false), 0, false, Result);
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
