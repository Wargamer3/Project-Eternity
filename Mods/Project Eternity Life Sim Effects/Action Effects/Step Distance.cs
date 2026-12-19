using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// How far a Step goes: a fixed distance for a character fast enough, or the Step allowance of the active stance when it is longer.
    /// The Step action and Dodging Roll both step with these rules.
    /// </summary>
    public sealed class StepDistance : EncounterStep
    {
        private readonly int MinimumSpeedFeet;
        private readonly int DistanceFeet;

        public StepDistance(int MinimumSpeedFeet, int DistanceFeet)
            : base(true)
        {
            this.MinimumSpeedFeet = MinimumSpeedFeet;
            this.DistanceFeet = DistanceFeet;
        }

        public override int GetDistance(PlayerCharacter Character)
        {
            int Speed = PracticeMath.LandSpeedFeet(Character);
            if (Speed < MinimumSpeedFeet)
            {
                return 0;
            }

            StepAllowance Allowance = Character.Combat.GetStanceStepAllowance();
            if (Speed >= Allowance.MinimumSpeedFeet)
            {
                return Math.Max(DistanceFeet, Allowance.DistanceFeet);
            }

            return DistanceFeet;
        }
    }
}
