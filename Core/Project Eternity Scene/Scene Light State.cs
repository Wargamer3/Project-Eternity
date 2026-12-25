using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What a light gives at one moment, on its way from one cue to another.
    /// </summary>
    public readonly struct SceneLightState
    {
        // Off for a cue that isn't enabled, and where there is none: the models are then lit as without the scene.
        public readonly bool IsOn;
        public readonly Vector3 Ambient;
        public readonly Vector3 Direction;
        public readonly Vector3 Color;
        public readonly Vector3 FillDirection;
        public readonly Vector3 FillColor;

        public SceneLightState(SceneLight Light)
        {
            IsOn = Light.Enabled;
            Ambient = CinematicScene.ReadVector(Light.Ambient, Vector3.One);
            Direction = CinematicScene.ReadVector(Light.Direction, Vector3.Up);
            Color = CinematicScene.ReadVector(Light.Color, Vector3.Zero);
            FillDirection = CinematicScene.ReadVector(Light.FillDirection, Vector3.Up);
            FillColor = CinematicScene.ReadVector(Light.FillColor, Vector3.Zero);
        }

        private SceneLightState(Vector3 Ambient, Vector3 Direction, Vector3 Color, Vector3 FillDirection, Vector3 FillColor)
        {
            IsOn = true;
            this.Ambient = Ambient;
            this.Direction = Direction;
            this.Color = Color;
            this.FillDirection = FillDirection;
            this.FillColor = FillColor;
        }

        /// <summary>
        /// The light part of the way from one to another. A light can't fade into none: it changes halfway.
        /// </summary>
        public static SceneLightState Mix(SceneLightState From, SceneLightState To, float Share)
        {
            if (Share <= 0)
            {
                return From;
            }

            if (Share >= 1)
            {
                return To;
            }

            if (!From.IsOn || !To.IsOn)
            {
                if (Share < 0.5f)
                {
                    return From;
                }

                return To;
            }

            return new SceneLightState(Vector3.Lerp(From.Ambient, To.Ambient, Share), Turn(From.Direction, To.Direction, Share), Vector3.Lerp(From.Color, To.Color, Share),
                Turn(From.FillDirection, To.FillDirection, Share), Vector3.Lerp(From.FillColor, To.FillColor, Share));
        }

        /// <summary>
        /// A direction turning into another at an even speed. Between two opposite ones, it goes over the top.
        /// </summary>
        private static Vector3 Turn(Vector3 From, Vector3 To, float Share)
        {
            if (From == Vector3.Zero || To == Vector3.Zero)
            {
                return Vector3.Lerp(From, To, Share);
            }

            Vector3 Start = Vector3.Normalize(From);
            Vector3 End = Vector3.Normalize(To);
            float Angle = System.MathF.Acos(MathHelper.Clamp(Vector3.Dot(Start, End), -1, 1));
            Vector3 Side = End - Start * Vector3.Dot(Start, End);
            if (Side.LengthSquared() < 0.0001f)
            {
                if (Angle < 1)
                {
                    return End;
                }

                Side = Vector3.Up - Start * Start.Y;
                if (Side.LengthSquared() < 0.0001f)
                {
                    Side = Vector3.Right - Start * Start.X;
                }
            }

            Side.Normalize();
            return Start * System.MathF.Cos(Angle * Share) + Side * System.MathF.Sin(Angle * Share);
        }
    }
}
