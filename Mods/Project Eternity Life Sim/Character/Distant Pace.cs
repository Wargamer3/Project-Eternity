using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The pace of someone who lives far from the players: they take their poses less often than the others, and past SlowDistance they also think and walk in longer
    // steps of time. The steps are longer still when no view holds them. Nothing stops altogether, because what they do can wait for the end of a motion.
    public sealed class DistantPace
    {
        // Nearer than this, a walk in longer steps would show: each of them would move the body by a few pixels.
        private const float SlowDistance = 48f * PracticeMath.UnitsPerMeter;

        // Two, four, six and twelve pictures at sixty a second. Each is a little short of it: pictures don't all last the same time.
        private static readonly TimeSpan PoseTime = TimeSpan.FromMilliseconds(29d);
        private static readonly TimeSpan SlowUpdateTime = TimeSpan.FromMilliseconds(29d);
        private static readonly TimeSpan SlowPoseTime = TimeSpan.FromMilliseconds(62d);
        private static readonly TimeSpan UnseenUpdateTime = TimeSpan.FromMilliseconds(96d);
        private static readonly TimeSpan UnseenPoseTime = TimeSpan.FromMilliseconds(196d);

        private readonly PlayerCharacter Owner;
        private TimeSpan TimeWithoutUpdate;
        private TimeSpan TimeWithoutPose;
        // Set by each view that holds the body.
        public bool WasSeen;

        public DistantPace(PlayerCharacter Owner)
        {
            this.Owner = Owner;
            WasSeen = true;
        }

        // A fight, a scene and a body moved by the physics follow every picture.
        public bool AllowsLongSteps()
        {
            bool IsMovedByPhysics = Owner.Movement.Physics != null && Owner.Movement.Physics.Drives(Owner);
            return !Owner.Combat.IsInCombat && Owner.SceneHold == null && !IsMovedByPhysics;
        }

        // Distance is how far the ground they stand on is from the nearest player.
        public void Update(GameTime gameTime, float Distance)
        {
            // At every picture.
            TimeSpan TimeBetweenUpdates = TimeSpan.Zero;
            TimeSpan TimeBetweenPoses = PoseTime;
            if (!WasSeen)
            {
                TimeBetweenUpdates = UnseenUpdateTime;
                TimeBetweenPoses = UnseenPoseTime;
            }
            else if (Distance > SlowDistance)
            {
                TimeBetweenUpdates = SlowUpdateTime;
                TimeBetweenPoses = SlowPoseTime;
            }

            WasSeen = false;
            TimeWithoutUpdate += gameTime.ElapsedGameTime;
            if (TimeWithoutUpdate >= TimeBetweenUpdates)
            {
                GameTime LongStep = new GameTime(gameTime.TotalGameTime, TimeWithoutUpdate);
                TimeWithoutUpdate = TimeSpan.Zero;
                Owner.Update(LongStep);
            }

            TimeWithoutPose += gameTime.ElapsedGameTime;
            if (TimeWithoutPose >= TimeBetweenPoses)
            {
                GameTime LongStep = new GameTime(gameTime.TotalGameTime, TimeWithoutPose);
                TimeWithoutPose = TimeSpan.Zero;
                Owner.Animation.PoseBody(LongStep);
            }
        }
    }
}
