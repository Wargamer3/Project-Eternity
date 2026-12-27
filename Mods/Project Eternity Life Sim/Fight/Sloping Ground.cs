using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The slope of the open ground under a straight way.
    public static class SlopingGround
    {
        private const float CheckedStepFeet = 2.5f;
        // How much the ground can rise between two steps, as over a stone, and how much it must go down for each foot of the way.
        private const float BumpFeet = .25f;
        private const float LeastDropPerFoot = .1f;

        // True when the ground goes down all the way from the creature to the point, which is in the frame of its chunk.
        public static bool GoesDownTo(PlayerCharacter Creature, Vector3 Point)
        {
            MapInfo Frame = CombatFrame.FrameOf(Creature);
            Vector3 Way = Point - Creature.Position;
            float Length = new Vector2(Way.X, Way.Y).Length();
            if (Length < 1f)
            {
                return true;
            }

            float StepUnits = PracticeMath.ToUnits(CheckedStepFeet);
            float StartHeight = CombatFrame.GetStandingHeight(Frame, Creature.Position);
            float LastHeight = StartHeight;
            for (float D = StepUnits; D < Length; D += StepUnits)
            {
                float Height = CombatFrame.GetStandingHeight(Frame, Creature.Position + Way * (D / Length));
                if (Height > LastHeight + PracticeMath.ToUnits(BumpFeet))
                {
                    return false;
                }

                LastHeight = Height;
            }

            float EndHeight = CombatFrame.GetStandingHeight(Frame, Point);
            return EndHeight <= LastHeight + PracticeMath.ToUnits(BumpFeet) && StartHeight - EndHeight >= Length * LeastDropPerFoot;
        }
    }
}
