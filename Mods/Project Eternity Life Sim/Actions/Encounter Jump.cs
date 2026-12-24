namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class EncounterJump
    {
        public readonly bool HasRunUp;
        public readonly bool FollowsRunUp;
        public readonly bool RequiresCheck;

        protected EncounterJump(bool HasRunUp, bool FollowsRunUp)
            : this(HasRunUp, FollowsRunUp, HasRunUp)
        {
        }

        protected EncounterJump(bool HasRunUp, bool FollowsRunUp, bool RequiresCheck)
        {
            this.HasRunUp = HasRunUp;
            this.FollowsRunUp = FollowsRunUp;
            this.RequiresCheck = RequiresCheck;
        }

        public abstract JumpOutcome GetOutcome(PlayerCharacter Character, bool Vertical, float RunUpFeet, int Natural);
    }

    public abstract class EncounterJumpStrike
    {
        public readonly bool CanEndInAir;
        // How many Strikes the jump gives. A single one is made where it ends. Several can each be made at any point of it, and count toward the multiple attack penalty once
        // all are made.
        public readonly int StrikeCount;

        protected EncounterJumpStrike(bool CanEndInAir)
            : this(CanEndInAir, 1)
        {
        }

        protected EncounterJumpStrike(bool CanEndInAir, int StrikeCount)
        {
            this.CanEndInAir = CanEndInAir;
            this.StrikeCount = StrikeCount;
        }

        public abstract Weapon GetAttack(OverworldEncounter Encounter, PlayerCharacter Character, PlayerCharacter Target);
    }

    public readonly struct JumpOutcome
    {
        public readonly int HorizontalFeet;
        public readonly int VerticalFeet;
        public readonly bool FallProne;
        public readonly string Result;
        // Whether the jump rolled its Athletics check, and its degree. A Leap, or a jump that fails it automatically, rolls none.
        public readonly bool IsChecked;
        public readonly StrikeDegree CheckDegree;

        public JumpOutcome(int HorizontalFeet, int VerticalFeet, bool FallProne, string Result)
        {
            this.HorizontalFeet = HorizontalFeet;
            this.VerticalFeet = VerticalFeet;
            this.FallProne = FallProne;
            this.Result = Result;
            IsChecked = false;
            CheckDegree = StrikeDegree.Failure;
        }

        // The landing of a jump that rolled its Athletics check with the degree.
        public JumpOutcome(JumpOutcome Landing, StrikeDegree CheckDegree)
        {
            HorizontalFeet = Landing.HorizontalFeet;
            VerticalFeet = Landing.VerticalFeet;
            FallProne = Landing.FallProne;
            Result = Landing.Result;
            IsChecked = true;
            this.CheckDegree = CheckDegree;
        }
    }

    public readonly struct JumpModifiers
    {
        public readonly int DifficultyReduction;
        public readonly int HorizontalFeet;
        public readonly int VerticalFeet;

        public JumpModifiers(int DifficultyReduction, int HorizontalFeet, int VerticalFeet)
        {
            this.DifficultyReduction = DifficultyReduction;
            this.HorizontalFeet = HorizontalFeet;
            this.VerticalFeet = VerticalFeet;
        }
    }
}
