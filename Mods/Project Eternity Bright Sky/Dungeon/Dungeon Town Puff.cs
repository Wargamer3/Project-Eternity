using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One sprite of the towns' effects (CEffect): a puff of a chimney's smoke or of a waterfall's spray, which moves, grows and fades out over
    /// its life, added to the picture.
    /// </summary>
    public class DungeonTownPuff
    {
        /// <summary>
        /// CEffect::Draw's colour over 128: a little less red than the picture.
        /// </summary>
        private static readonly Vector3 Tint = new Vector3(0x68 / 128f, 1f, 1f);

        /// <summary>
        /// Whether it shows the spray's picture, the smoke's otherwise.
        /// </summary>
        public readonly bool IsSpray;
        public readonly Rectangle Source;
        public readonly int Life;
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 Acceleration;

        /// <summary>
        /// How far it sways each tick along X and Z, and the turn of its sine a tick.
        /// </summary>
        public Vector2 Sway;
        public Vector2 SwayRate;
        public Vector2 Scale;
        public Vector2 ScaleVelocity;
        public float Opacity;
        private readonly float OpacityStep;
        private int Age;

        public DungeonTownPuff(bool IsSpray, Rectangle Source, Vector3 Position, int Life, float Opacity)
        {
            this.IsSpray = IsSpray;
            this.Source = Source;
            this.Position = Position;
            this.Life = Life;
            this.Opacity = Opacity;
            OpacityStep = Opacity / Life;
            Velocity = Vector3.Zero;
            Acceleration = Vector3.Zero;
            Sway = Vector2.Zero;
            SwayRate = Vector2.Zero;
            Scale = Vector2.One;
            ScaleVelocity = Vector2.Zero;
            Age = 0;
        }

        public bool IsOver
        {
            get
            {
                return Age > Life;
            }
        }

        /// <summary>
        /// CEffect::Step.
        /// </summary>
        public void Step()
        {
            ++Age;
            Position += Velocity;
            Velocity += Acceleration;
            Position.X += Sway.X * (float)Math.Sin(Age * SwayRate.X);
            Position.Z += Sway.Y * (float)Math.Sin(Age * SwayRate.Y);
            Scale += ScaleVelocity;
            Opacity = MathHelper.Clamp(Opacity - OpacityStep, 0f, 1f);
        }

        public Vector3 GetColor()
        {
            return Tint * Opacity;
        }
    }
}
