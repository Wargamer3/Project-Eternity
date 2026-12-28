using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature pushed in a straight line, in steps of 5 feet.
    public sealed class ForcedPush : ForcedMovement
    {
        public const float StepFeet = 5f;

        public readonly int Steps;
        public readonly Vector3 Direction;
        // What follows the push. Null for none.
        public readonly CombatPushRule PushRule;
        // The creature that pushes can Stride after the other one, as after a Shove.
        public readonly bool CanBeFollowed;

        public ForcedPush(PlayerCharacter Mover, PlayerCharacter MovedCreature, int Steps, Vector3 Direction, CombatPushRule PushRule, bool CanBeFollowed)
            : base(Mover, MovedCreature, Steps * StepFeet, CanBeFollowed)
        {
            this.Steps = Steps;
            this.Direction = Direction;
            this.PushRule = PushRule;
            this.CanBeFollowed = CanBeFollowed;
        }

        public int GetAllowedSteps()
        {
            return Math.Min(Steps, (int)(AllowedFeet / StepFeet));
        }

        public override void Finish(OverworldEncounter Encounter)
        {
            Encounter.FinishCombatPush(this);
        }
    }
}
