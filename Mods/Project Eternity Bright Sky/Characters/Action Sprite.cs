using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One picture an effect script draws (_ES_SPRITE): a square of its texture block facing the camera at a world position, sized by put size
    /// times scale and turned in the screen by rotz, with the PS2's colours (128 is the texture's own colour, 0 to 255) and a blend mode.
    /// Its script sets it with the _SPT functions; each tick after the script it moves by its velocities, which move by their accelerations,
    /// and its colour and scale close in on their targets when a divisor is set. A blinking sprite's colour swings with the sine of its phase,
    /// which moves each time it is drawn.
    /// </summary>
    public class ActionSprite
    {
        /// <summary>
        /// SetAlpha's modes: the PS2 blends Cs x As + Cd x (1 - As), Cs x As + Cd, Cd - Cs x As, no blend, Cs + Cd.
        /// </summary>
        public const int BlendKeep = 0;
        public const int BlendNormal = 1;
        public const int BlendAdd = 2;
        public const int BlendSubtract = 3;
        public const int BlendOpaque = 4;
        public const int BlendAddNoAlpha = 5;

        private const float TwoPi = (float)(Math.PI * 2.0);

        public bool IsDrawn;
        public int Blend;
        public Vector3 Position;
        public Vector4 SourceRectangle;
        public Vector4 Color;
        public Vector2 Scale;
        public Vector2 PutSize;
        public float RotationZ;
        public Vector3 PositionVelocity;
        public Vector3 PositionAcceleration;
        public Vector4 ColorVelocity;
        public Vector4 ColorAcceleration;
        public float RotationVelocity;
        public float RotationAcceleration;
        public Vector2 ScaleVelocity;
        public Vector2 ScaleAcceleration;
        public Vector2 ScaleTarget;
        public float ScaleDivisor;
        public Vector4 ColorTarget;
        public float ColorDivisor;
        public Vector4 BlinkAmplitude;
        public float BlinkSpeed;
        public float BlinkPhase;

        public ActionSprite()
        {
            Initialize();
        }

        /// <summary>
        /// _SPT_INIT_SPRITE's defaults.
        /// </summary>
        public void Initialize()
        {
            IsDrawn = false;
            Blend = BlendNormal;
            Position = Vector3.Zero;
            SourceRectangle = Vector4.Zero;
            Color = new Vector4(128f, 128f, 128f, 128f);
            Scale = Vector2.One;
            PutSize = Vector2.Zero;
            RotationZ = 0f;
            PositionVelocity = Vector3.Zero;
            PositionAcceleration = Vector3.Zero;
            ColorVelocity = Vector4.Zero;
            ColorAcceleration = Vector4.Zero;
            RotationVelocity = 0f;
            RotationAcceleration = 0f;
            ScaleVelocity = Vector2.Zero;
            ScaleAcceleration = Vector2.Zero;
            ScaleTarget = Vector2.Zero;
            ScaleDivisor = -1f;
            ColorTarget = Vector4.Zero;
            ColorDivisor = -1f;
            BlinkAmplitude = Vector4.Zero;
            BlinkSpeed = 0f;
            BlinkPhase = 0f;
        }

        /// <summary>
        /// CEffectScriptMan::Step's move of a sprite, after its script ran.
        /// </summary>
        public void Step()
        {
            Position += PositionVelocity;
            PositionVelocity += PositionAcceleration;
            RotationZ = AngleLimit(RotationZ + RotationVelocity);
            RotationVelocity += RotationAcceleration;
            if (!(RotationVelocity <= TwoPi))
            {
                RotationVelocity = TwoPi;
            }

            Color += ColorVelocity;
            ColorVelocity += ColorAcceleration;
            if (ColorDivisor > 0f)
            {
                Color += (ColorTarget - Color) / ColorDivisor;
            }

            Scale += ScaleVelocity;
            ScaleVelocity += ScaleAcceleration;
            if (ScaleDivisor > 0f)
            {
                Scale += (ScaleTarget - Scale) / ScaleDivisor;
            }
        }

        /// <summary>
        /// DrawEffSptSprite's colour of the sprite, each part kept within 0 to 255: a blinking sprite swings by its amplitude, and its phase moves.
        /// </summary>
        public Vector4 GetDrawColor()
        {
            Vector4 DrawColor = Color;
            if (BlinkSpeed != 0f)
            {
                DrawColor += (float)Math.Sin(BlinkPhase) * BlinkAmplitude;
                BlinkPhase = AngleLimit(BlinkPhase + BlinkSpeed);
            }

            return Vector4.Clamp(DrawColor, Vector4.Zero, new Vector4(255f, 255f, 255f, 255f));
        }

        /// <summary>
        /// mgAngleLimit: an angle brought within -pi to pi.
        /// </summary>
        public static float AngleLimit(float Angle)
        {
            while (Angle > MathHelper.Pi)
            {
                Angle -= TwoPi;
            }

            while (Angle < -MathHelper.Pi)
            {
                Angle += TwoPi;
            }

            return Angle;
        }
    }
}
