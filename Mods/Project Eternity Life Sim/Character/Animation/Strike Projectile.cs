using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What flies from a ranged Strike to its target: its model and how it goes through the air.
    public sealed class StrikeProjectile
    {
        // A weapon is as long as its model in metres. This many units of a body make a metre.
        private const float BodyUnitsPerMeter = 20.88f;
        // A thrown weapon that reaches farther than this is a javelin or a spear.
        private const float KnifeRangeFeet = 10f;
        // A ring, a star or a boomerang, nearly as wide as it is long, spins flat. How much it leans to the side, in degrees.
        private const float RoundWidthShare = .55f;
        private const float RoundThicknessShare = .2f;
        private const float RoundTurnsPerSecond = 6f;
        private const float RoundLean = 18f;

        // Length, speed in metres a second, rise of the arc as a share of the distance, turns a second, and if it stays in what it hits.
        private static readonly StrikeProjectile Rock = new StrikeProjectile("Sling Stone.glb", .16f, 16f, .1f, 2f, false);
        private static readonly StrikeProjectile Spike = new StrikeProjectile("Crossbow Bolt.glb", .3f, 22f, .06f, 0f, true);
        private static readonly StrikeProjectile Flask = new StrikeProjectile("Bomb Flask.glb", .2f, 13f, .16f, 1.5f, false);
        // A creature without a model for the weapon it throws.
        private static readonly StrikeProjectile Javelin = new StrikeProjectile(new WeaponVisual { ModelPath = "Leaf Spear.glb", Scale = BodyUnitsPerMeter * .7f }, 0f);
        private static readonly StrikeProjectile Knife = new StrikeProjectile(new WeaponVisual { ModelPath = "Baselard.glb", Scale = BodyUnitsPerMeter * .75f }, 3.5f);

        public readonly WeaponVisual Visual;
        // The model of a weapon points along its blade from the hand that holds it. The others point ahead, are 1 long and turn around their middle.
        public readonly bool IsWeapon;
        public readonly float SpeedMeters;
        public readonly float ArcRise;
        private readonly float TurnsPerSecond;
        public readonly bool StaysInTarget;
        private readonly float LengthMeters;

        public StrikeProjectile(string ModelPath, float LengthMeters, float SpeedMeters, float ArcRise, float TurnsPerSecond, bool StaysInTarget)
        {
            Visual = new WeaponVisual { ModelPath = ModelPath };
            this.LengthMeters = LengthMeters;
            this.SpeedMeters = SpeedMeters;
            this.ArcRise = ArcRise;
            this.TurnsPerSecond = TurnsPerSecond;
            this.StaysInTarget = StaysInTarget;
        }

        private StrikeProjectile(WeaponVisual Visual, float TurnsPerSecond)
        {
            this.Visual = Visual;
            this.TurnsPerSecond = TurnsPerSecond;
            IsWeapon = true;
            SpeedMeters = 17f;
            ArcRise = .08f;
            StaysInTarget = true;
        }

        // What flies from a Strike with this weapon, null for a Strike that sends nothing to be seen.
        public static StrikeProjectile GetSent(Weapon ShotWeapon)
        {
            TechniqueShot Shot = ShotWeapon.GetShotTechnique().Shot;
            if (Shot.ThrowsWeapon)
            {
                return GetThrown(ShotWeapon);
            }

            return Shot.Projectile.GetProjectile();
        }

        // What the hand throws for this Strike: the weapon itself when it has a model, or else what its damage and its reach say it is.
        public static StrikeProjectile GetThrown(Weapon ThrownWeapon)
        {
            if (ThrownWeapon.WeaponGroup == Weapon.WeaponGroups.Bomb || ThrownWeapon.HasTraitNamed("Splash"))
            {
                return Flask;
            }

            if (ThrownWeapon.GetShownVisual() != null)
            {
                float TurnsPerSecond = 3.5f;
                if (ThrownWeapon.WeaponGroup == Weapon.WeaponGroups.Spear || ThrownWeapon.WeaponGroup == Weapon.WeaponGroups.Polearm || ThrownWeapon.WeaponGroup == Weapon.WeaponGroups.Dart)
                {
                    TurnsPerSecond = 0f;
                }

                return new StrikeProjectile(ThrownWeapon.GetShownVisual(), TurnsPerSecond);
            }

            if (ThrownWeapon.DamageType == "Bludgeoning")
            {
                return Rock;
            }

            if (string.IsNullOrEmpty(ThrownWeapon.Material))
            {
                return Spike;
            }

            if (ThrownWeapon.DamageType == "Piercing" && ThrownWeapon.GetRangeIncrementFeet() > KnifeRangeFeet)
            {
                return Javelin;
            }

            return Knife;
        }

        public float GetFlightSeconds(float Distance)
        {
            return Distance / (SpeedMeters * PracticeMath.UnitsPerMeter);
        }

        // Its length in the world, thrown by a body of this scale.
        public float GetWorldLength(LifeSimRenderResources Resources, float BodyScale)
        {
            if (IsWeapon)
            {
                return Visual.GetModelLength(Resources) * Visual.Scale * BodyScale;
            }

            return LengthMeters * PracticeMath.UnitsPerMeter;
        }

        public float GetTurnsPerSecond(LifeSimRenderResources Resources)
        {
            if (IsWeapon && SpinsFlat(Resources))
            {
                return RoundTurnsPerSecond;
            }

            return TurnsPerSecond;
        }

        // How it is turned in its flight, after this many turns.
        public Matrix GetSpin(LifeSimRenderResources Resources, float Turns)
        {
            if (IsWeapon && SpinsFlat(Resources))
            {
                return Matrix.CreateRotationY(MathHelper.TwoPi * Turns) * Matrix.CreateRotationZ(MathHelper.ToRadians(RoundLean));
            }

            return Matrix.CreateRotationX(-MathHelper.TwoPi * Turns);
        }

        // Brings the model to its size in the world, around its middle, pointing along -Z.
        public Matrix GetModelMatrix(LifeSimRenderResources Resources, float BodyScale)
        {
            if (!IsWeapon)
            {
                return Matrix.CreateScale(LengthMeters * PracticeMath.UnitsPerMeter);
            }

            Vector3 Middle = Vector3.UnitY * (Visual.GetModelLength(Resources) * .5f);
            if (!Visual.HasChain(Resources))
            {
                BoundingBox Bounds = Visual.GetModelBounds(Resources);
                Middle.Y = (Bounds.Min.Y + Bounds.Max.Y) * .5f;
                if (SpinsFlat(Resources))
                {
                    Middle.X = (Bounds.Min.X + Bounds.Max.X) * .5f;
                }
            }

            return Matrix.CreateTranslation(-Middle) * Matrix.CreateScale(Visual.Scale * BodyScale) * Matrix.CreateRotationX(-MathHelper.PiOver2);
        }

        private bool SpinsFlat(LifeSimRenderResources Resources)
        {
            BoundingBox Bounds = Visual.GetModelBounds(Resources);
            Vector3 Size = Bounds.Max - Bounds.Min;
            return Size.X > Size.Y * RoundWidthShare && Size.Z < Size.Y * RoundThicknessShare;
        }
    }
}
