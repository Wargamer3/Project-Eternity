using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.InitialRealityXIIIScreen
{
    /// <summary>
    /// The sun of a place behind its clouds, as the game shows it: a disc of light over what is very far, that is stretched from the sun like rays. It says where the sun
    /// is in the picture and how strong it is, the finish draws it.
    /// </summary>
    public sealed class StageSunRays
    {
        private const float FramesPerSecond = 60;
        // The sun fades away between these two angles to the way the camera looks, written as the game counts them: from 1 in front to 0 behind.
        private const float FirstFacing = 0.5f;
        private const float FullFacing = 2f / 3;
        // How far the rays turn around the sun, one way then the other.
        private const float WidestTurn = 0.1f;

        // How fast each number trembles, three speeds for each: the size of the disc, the first share, what each step keeps, then the turn.
        private static readonly float[] ArraySpeed = new float[] { 1, 0.5f, 0.1f, 0.8f, 0.2f, 0.6f, 0.9f, 0.3f, 0.8f, 0.17f, 1.02f, 1.7f };

        // Where the sun is in the world, then how far from the middle of the picture it can be.
        private readonly Vector4 SunPlace;
        // Its colour in the middle, then the size of the disc.
        private readonly Vector4 MiddleColor;
        // Its colour around the disc, then the distance where the sky starts.
        private readonly Vector4 EdgeColor;
        // How much of the first step a pixel takes, how much of that each step keeps, how many times the rays are stretched, then how much of them is seen.
        private readonly Vector4 Stretch;
        // How much the first share, what is kept and the size tremble, then 1 when the rays are softened at last.
        private readonly Vector4 Tremble;

        #region Properties

        // Where the sun is in the picture, the shape of the picture, then the size of the disc.
        public Vector4 Center { get; private set; }
        // The first share, what each step keeps, how far the rays are turned, then how much of them is seen.
        public Vector4 Strength { get; private set; }
        public Vector4 DiscColor => MiddleColor;
        public Vector4 SkyColor => EdgeColor;
        public int StretchCount => Convert.ToInt32(Stretch.Z);
        public bool IsSoftened => Tremble.W > 0;
        public bool IsSeen => Strength.W > 0;

        #endregion

        public StageSunRays(Vector4 SunPlace, Vector4 MiddleColor, Vector4 EdgeColor, Vector4 Stretch, Vector4 Tremble)
        {
            this.SunPlace = SunPlace;
            this.MiddleColor = MiddleColor;
            this.EdgeColor = EdgeColor;
            this.Stretch = Stretch;
            this.Tremble = Tremble;
        }

        /// <summary>
        /// Finds the sun in the picture. It only depends on the frame, so that a scene looks the same each time it is played.
        /// </summary>
        /// <param name="PictureShape">How wide the picture is beside its height.</param>
        public void Read(Matrix View, Matrix Projection, int Frame, float PictureShape)
        {
            Vector3 SunPosition = new Vector3(SunPlace.X, SunPlace.Y, SunPlace.Z);
            Vector3 ViewDirection = new Vector3(-View.M13, -View.M23, -View.M33);
            Vector3 SunDirection = Vector3.Normalize(SunPosition - Matrix.Invert(View).Translation);
            float Facing = (1 + Vector3.Dot(SunDirection, ViewDirection)) / 2;
            float SeenShare = Math.Clamp((Facing - FirstFacing) / (FullFacing - FirstFacing), 0, 1);

            Vector4 SunOnScreen = Vector4.Transform(new Vector4(SunPosition, 1), View * Projection);
            Vector2 FromMiddle = new Vector2(SunOnScreen.X, SunOnScreen.Y) / SunOnScreen.W;
            float MiddleDistance = FromMiddle.Length();
            if (MiddleDistance > SunPlace.W)
            {
                FromMiddle *= SunPlace.W / MiddleDistance;
            }

            float Seconds = Frame / FramesPerSecond;
            float Size = MiddleColor.W * (1 + Tremble.Z * GetTremor(0, Seconds));
            float FirstShare = Stretch.X * (1 + Tremble.X * GetTremor(1, Seconds));
            float KeptShare = Stretch.Y * (1 + Tremble.Y * GetTremor(2, Seconds));
            Center = new Vector4(Math.Clamp(0.5f + FromMiddle.X / 2, 0, 1), Math.Clamp(0.5f - FromMiddle.Y / 2, 0, 1), PictureShape, Size);
            Strength = new Vector4(FirstShare, KeptShare, WidestTurn * GetTremor(3, Seconds), Stretch.W * SeenShare);
        }

        // From -1 to 1.
        private static float GetTremor(int TremorIndex, float Seconds)
        {
            float Tremor = 0;
            for (int S = 0; S < 3; S++)
            {
                Tremor += MathF.Sin(ArraySpeed[TremorIndex * 3 + S] * Seconds);
            }

            return Tremor / 3;
        }
    }
}
