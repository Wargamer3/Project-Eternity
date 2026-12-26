using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The fire and the smoke of a gun, from the mouth of its barrel at the moment the body fires it.
    public sealed class MuzzleBlast
    {
        // A body that wasn't drawn by then fired out of sight.
        private const float LongestWaitSeconds = .1f;
        // The smoke gathers this far ahead of the barrel.
        private const float CloudMeters = .8f;
        private const float LightMeters = 6f;
        private const float LightStrength = 1.4f;
        private const float LightSeconds = .14f;

        private readonly PlayerCharacter Shooter;
        private readonly Weapon Gun;
        private readonly float ReleaseSeconds;
        private float ElapsedSeconds;
        private bool HasFired;

        public MuzzleBlast(PlayerCharacter Shooter, Weapon Gun, float ReleaseSeconds)
        {
            this.Shooter = Shooter;
            this.Gun = Gun;
            this.ReleaseSeconds = ReleaseSeconds;
        }

        public void Advance(float Seconds)
        {
            ElapsedSeconds += Seconds;
        }

        public bool HasEnded()
        {
            return HasFired || ElapsedSeconds > ReleaseSeconds + LongestWaitSeconds;
        }

        // Called while the body is drawn, when the place of its gun is known.
        public void StartWhenFired(LifeSimRenderResources Resources)
        {
            if (HasFired || ElapsedSeconds < ReleaseSeconds)
            {
                return;
            }

            HasFired = true;
            WeaponVisual Visual = Gun.GetShownVisual();
            if (!Visual.HasMuzzle(Resources))
            {
                return;
            }

            // The model of a gun is in metres, and the effects are in world units.
            Matrix Muzzle = Matrix.CreateScale(1f / PracticeMath.UnitsPerMeter) * Visual.GetMuzzle(Resources) * Shooter.Animation.GetWeaponWorld(Gun);
            Vector3 Mouth = WorldAnchor.Absolute(Muzzle.Translation);
            Muzzle.Translation = Vector3.Zero;
            WorldBurst Flash = new WorldBurst(WorldBursts.GunFlash, Mouth, Muzzle);
            Flash.Light = new BurstLight(new Vector3(1f, .72f, .38f) * LightStrength, LightMeters * PracticeMath.UnitsPerMeter, Vector3.Zero, LightSeconds);
            WorldBursts.Add(Flash);
            Vector3 Cloud = Mouth + Muzzle.Up * (CloudMeters * PracticeMath.UnitsPerMeter);
            WorldBursts.Add(WorldBursts.GunSmoke, Cloud, Matrix.CreateScale(Muzzle.Up.Length()));
        }
    }
}
