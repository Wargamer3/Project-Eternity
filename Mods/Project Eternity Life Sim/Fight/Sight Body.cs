using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The points of a creature's body that can be seen and shot at, as tall as the creature stands, crouches or lies: its head, its hips, its elbows and its knees. What
    // hides some of them gives it cover, and what hides all of them hides it. The points are in the world model space, where up is Y.
    public sealed class SightBody
    {
        public const int PointCount = 6;
        // Where the points are, as shares of the height of the body.
        private const float HeadShare = .88f;
        private const float ElbowShare = .63f;
        private const float HipShare = .5f;
        private const float KneeShare = .25f;
        // How far the elbows and the knees are to each side, as shares of its radius.
        private const float ElbowSpread = .69f;
        private const float KneeSpread = .55f;
        // How much of its height it keeps.
        private const float CrouchedShare = .62f;
        private const float LyingShare = .25f;

        private readonly Vector3 Feet;
        private readonly float Height;
        // Where the eyes are above the feet.
        private readonly float EyesHeight;
        private readonly float Radius;

        private SightBody(Vector3 Feet, float Height, float EyesHeight, float Radius)
        {
            this.Feet = Feet;
            this.Height = Height;
            this.EyesHeight = EyesHeight;
            this.Radius = Radius;
        }

        // The body of a creature as others see it at that place. One that crouches in a fight keeps its head up to follow it, so a wall it could look over never hides it
        // completely.
        public static SightBody CreateSeen(PlayerCharacter Creature, Vector3 Feet)
        {
            if (IsLying(Creature))
            {
                return Create(Creature, Feet, LyingShare, LyingShare);
            }

            if (Creature.Movement.CurrentPose != Pose.Crouch)
            {
                return Create(Creature, Feet, 1f, 1f);
            }

            if (Creature.Combat.CombatEncounter == null)
            {
                return Create(Creature, Feet, CrouchedShare, CrouchedShare);
            }

            return Create(Creature, Feet, CrouchedShare, 1f);
        }

        // The body of a creature that looks or attacks from that place: it rises from its crouch to do so, but not from the ground.
        public static SightBody CreateLooking(PlayerCharacter Creature, Vector3 Feet)
        {
            if (IsLying(Creature))
            {
                return Create(Creature, Feet, LyingShare, LyingShare);
            }

            return Create(Creature, Feet, 1f, 1f);
        }

        // BodyShare and EyesShare: how much of its standing height the body and the eyes keep.
        private static SightBody Create(PlayerCharacter Creature, Vector3 Feet, float BodyShare, float EyesShare)
        {
            float StandingHeight = Creature.Animation.GetStandingHeight();
            return new SightBody(Feet, StandingHeight * BodyShare, StandingHeight * EyesShare * HeadShare, PhysicsManager.CharacterRadius * StandingHeight / PhysicsManager.CharacterLength);
        }

        private static bool IsLying(PlayerCharacter Creature)
        {
            return Creature.Combat.Prone || Creature.CurrentHP <= 0 || Creature.Movement.CurrentPose == Pose.Crawl;
        }

        public Vector3 GetEyes()
        {
            return Feet + Vector3.Up * EyesHeight;
        }

        public Vector3 GetFeet()
        {
            return Feet;
        }

        // How far above its feet the body goes.
        public float GetTop()
        {
            return MathHelper.Max(Height, EyesHeight);
        }

        // The same body, lower to fit under a ceiling at that height above its feet.
        public SightBody CreateStooping(float CeilingHeight)
        {
            float Share = CeilingHeight / GetTop();
            return new SightBody(Feet, Height * Share, EyesHeight * Share, Radius);
        }

        // The points, the easiest to see first, for someone who looks from there: the elbows and the knees are on both sides of the line between the two.
        public Vector3[] GetPoints(Vector3 SeenFrom)
        {
            Vector3 Side = Vector3.Cross(Vector3.Up, Feet - SeenFrom);
            if (Side.LengthSquared() < .001f)
            {
                Side = Vector3.UnitX;
            }

            Side = Vector3.Normalize(Side) * Radius;
            Vector3 Elbows = Feet + Vector3.Up * (Height * ElbowShare);
            Vector3 Knees = Feet + Vector3.Up * (Height * KneeShare);
            return new Vector3[]
            {
                GetEyes(), Elbows + Side * ElbowSpread, Elbows - Side * ElbowSpread, Feet + Vector3.Up * (Height * HipShare), Knees + Side * KneeSpread, Knees - Side * KneeSpread
            };
        }

        // The space the body fills, for what passes through it. A small creature still stands in the way of a shot over its head.
        public BoundingBox GetBox()
        {
            float BoxRadius = MathHelper.Max(Radius, PhysicsManager.CharacterRadius);
            float BoxHeight = MathHelper.Max(Height, PhysicsManager.CharacterLength);
            return new BoundingBox(Feet - new Vector3(BoxRadius, 0f, BoxRadius), Feet + new Vector3(BoxRadius, BoxHeight, BoxRadius));
        }
    }
}
