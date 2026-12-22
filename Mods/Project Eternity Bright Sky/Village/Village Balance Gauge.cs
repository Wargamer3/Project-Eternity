using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The four numbered plates at the bottom of the screen while the party builds Balance Valley (DrawEditSystem): the heavier ground's is the lower one,
    /// all are blue once the grounds are level, and the one under the cursor is the brighter.
    /// </summary>
    public class VillageBalanceGauge
    {
        private const float MaximumDrop = 20f;
        private const float DropRate = 1f / 12f;
        private const int FirstLeft = 300;
        private const int PlateSpace = 48;
        private const int PlateRise = 44;
        private const int DigitLeft = 17;
        private const int DigitRise = 34;
        private static readonly Rectangle PlateSource = new Rectangle(82, 0, 46, 124);
        private static readonly Rectangle DigitSource = new Rectangle(0, 74, 12, 16);
        private static readonly Color UnevenColor = BrightSkyInterface.GetColor(90, 20, 10, 48);
        private static readonly Color UnevenFocusColor = BrightSkyInterface.GetColor(180, 40, 20, 77);
        private static readonly Color LevelColor = BrightSkyInterface.GetColor(30, 60, 90, 48);
        private static readonly Color LevelFocusColor = BrightSkyInterface.GetColor(60, 120, 180, 77);

        private readonly VillageMap Map;
        private readonly Texture2D Sheet;
        private readonly float[] ArrayDrop;

        public VillageBalanceGauge(VillageMap Map, Texture2D Sheet)
        {
            this.Map = Map;
            this.Sheet = Sheet;
            ArrayDrop = new float[VillageBalance.GroundCount];
        }

        private float GetTargetDrop(int Ground)
        {
            return MathHelper.Clamp(Map.Balance.GetExcess(Ground), -MaximumDrop, MaximumDrop);
        }

        /// <summary>
        /// InitBalanceDraw: the party starts to build.
        /// </summary>
        public void Reset()
        {
            for (int G = 0; G < VillageBalance.GroundCount; ++G)
            {
                ArrayDrop[G] = GetTargetDrop(G);
            }
        }

        public void Step()
        {
            for (int G = 0; G < VillageBalance.GroundCount; ++G)
            {
                ArrayDrop[G] += (GetTargetDrop(G) - ArrayDrop[G]) * DropRate;
            }
        }

        /// <summary>
        /// CheckFocusBalanceParts: the ground a place is over, or NoGround.
        /// </summary>
        private int GetGroundAt(Vector3 Position)
        {
            for (int G = 0; G < VillageBalance.GroundCount; ++G)
            {
                VillagePlacedPart Ground = Map.ListPlacedPart[G];
                Vector3 Local = Vector3.Transform(Position, Matrix.Invert(Ground.GetWorld()));
                if (Local.X >= Ground.Part.Minimum.X && Local.X <= Ground.Part.Maximum.X && Local.Z >= Ground.Part.Minimum.Z && Local.Z <= Ground.Part.Maximum.Z)
                {
                    return G;
                }
            }

            return VillageBalance.NoGround;
        }

        public void Draw(CustomSpriteBatch g, Vector3 CursorPosition)
        {
            Color PlateColor = UnevenColor;
            Color FocusColor = UnevenFocusColor;
            if (Map.Balance.IsLevel)
            {
                PlateColor = LevelColor;
                FocusColor = LevelFocusColor;
            }

            int FocusedGround = GetGroundAt(CursorPosition);
            for (int G = 0; G < VillageBalance.GroundCount; ++G)
            {
                Color GroundColor = PlateColor;
                if (G == FocusedGround)
                {
                    GroundColor = FocusColor;
                }

                int Left = FirstLeft + G * PlateSpace;
                int Bottom = BrightSky2Interface.MenuHeight + (int)ArrayDrop[G];
                Rectangle Digit = DigitSource;
                Digit.X += G * DigitSource.Width;
                g.Draw(Sheet, new Rectangle(Left, Bottom - PlateRise, PlateSource.Width, PlateSource.Height), PlateSource, GroundColor);
                g.Draw(Sheet, new Rectangle(Left + DigitLeft, Bottom - DigitRise, DigitSource.Width, DigitSource.Height), Digit, GroundColor);
            }
        }
    }
}
