using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// How far a wild creature notices a sorcerer: farther when they run, much less when they sneak or come from behind.
    /// </summary>
    public static class WildSight
    {
        private const float RunningShare = 1.3f;
        // Low enough to come within reach of a shy one before it notices.
        private const float SneakingShare = 0.35f;
        private const float BehindShare = 0.5f;
        // In units per second. A walk is slower.
        private const float RunningSpeed = 3.5f * PracticeMath.UnitsPerMeter;

        public static bool Notices(NavMapGameManager MapManager, PlayerCharacter Creature, PlayerCharacter Visitor, float RangeMeters)
        {
            Vector3 ToVisitor = ArenaGround.GetWorldPosition(Visitor) - ArenaGround.GetWorldPosition(Creature);
            float Range = RangeMeters * PracticeMath.UnitsPerMeter;
            // Low on the ground, still or on the move.
            if (Visitor.Movement.Sneak.Active || Visitor.Movement.CurrentPose == Pose.Crouch)
            {
                Range *= SneakingShare;
            }
            else if (MapManager.Physics.HorizontalSpeed(Visitor) > RunningSpeed)
            {
                Range *= RunningShare;
            }

            Vector3 Facing = new Vector3(Creature.RotationMatrix.M31, Creature.RotationMatrix.M33, 0f);
            if (Vector3.Dot(Facing, ToVisitor) < 0f)
            {
                Range *= BehindShare;
            }

            return ToVisitor.Length() <= Range && RangedCover.HasClearSight(Creature, ArenaGround.GetLocalPosition(Creature, ArenaGround.GetWorldPosition(Visitor)));
        }
    }
}
