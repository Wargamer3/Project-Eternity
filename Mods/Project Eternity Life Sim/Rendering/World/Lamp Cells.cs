using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The lamps of the picture, in one texture for the shaders. The land around the eye is cut in square cells, and each cell holds the numbers of the lamps that reach
    /// over it, so a pixel only looks at the lamps around it. Lamp Cells.fxh reads them.
    /// </summary>
    public sealed class LampCells
    {
        // A number fits in a byte, whose 0 means no lamp.
        public const int MostLamps = 255;
        // How wide a cell is, in world units, and how many there are on each side of the land.
        private const float CellSize = 8f * PracticeMath.UnitsPerMeter;
        private const int SideCells = 128;
        // A cell is one texel. Each of its four values holds three numbers, which a float keeps exactly.
        public const int LampsPerCell = 12;
        private const int NumbersPerValue = 3;
        // The lamps take the first row of the texture and their colors the second one. The cells follow, a row of them in half a row of texels.
        private const int TextureWidth = 256;
        private const int LampRows = 2;
        private const int TextureHeight = LampRows + SideCells * SideCells / TextureWidth;
        // A floor stands between the lamps of two storeys: in a full cell, a lamp that hangs higher or lower counts as this many times farther.
        private const float HeightWeight = 4f;
        // A lamp also goes in the cells it only comes close to: the shader does not round as the code does.
        private const float Margin = 4f;

        private readonly byte[] ArrayNumber;
        private readonly byte[] ArrayHeldCount;
        private readonly Vector4[] ArrayTexel;
        private Texture2D Texture;
        private Vector2 Corner;
        private float EyeHeight;

        public LampCells()
        {
            ArrayNumber = new byte[SideCells * SideCells * LampsPerCell];
            ArrayHeldCount = new byte[SideCells * SideCells];
            ArrayTexel = new Vector4[TextureWidth * TextureHeight];
        }

        public void Start(Vector3 Eye)
        {
            Corner = new Vector2(Eye.X, Eye.Z) - new Vector2(SideCells * CellSize * 0.5f);
            EyeHeight = Eye.Y;
            Array.Clear(ArrayNumber, 0, ArrayNumber.Length);
            Array.Clear(ArrayHeldCount, 0, ArrayHeldCount.Length);
        }

        // Numbers go from 1.
        public void Add(int Number, Vector4 Light, Vector4 LightColor)
        {
            ArrayTexel[Number - 1] = Light;
            ArrayTexel[TextureWidth + Number - 1] = LightColor;
            Vector2 Place = new Vector2(Light.X, Light.Z) - Corner;
            float Reach = Light.W + Margin;
            int FirstColumn = Math.Max(0, GetCell(Place.X - Reach));
            int LastColumn = Math.Min(SideCells - 1, GetCell(Place.X + Reach));
            int FirstRow = Math.Max(0, GetCell(Place.Y - Reach));
            int LastRow = Math.Min(SideCells - 1, GetCell(Place.Y + Reach));
            for (int R = FirstRow; R <= LastRow; R++)
            {
                for (int C = FirstColumn; C <= LastColumn; C++)
                {
                    Vector2 Low = new Vector2(C, R) * CellSize;
                    if (Vector2.DistanceSquared(Vector2.Clamp(Place, Low, Low + new Vector2(CellSize)), Place) <= Reach * Reach)
                    {
                        AddToCell(Number, Light, R * SideCells + C, Low + new Vector2(CellSize * 0.5f));
                    }
                }
            }
        }

        private static int GetCell(float Place)
        {
            return Convert.ToInt32(MathF.Floor(Math.Clamp(Place / CellSize, -1f, SideCells)));
        }

        private void AddToCell(int Number, Vector4 Light, int Cell, Vector2 Middle)
        {
            int Slot = ArrayHeldCount[Cell];
            if (Slot < LampsPerCell)
            {
                ArrayHeldCount[Cell]++;
            }
            else
            {
                // A full cell keeps the lamps nearest to its middle, at the height of the eye: those of the storey the player is on come before those of the others.
                Slot = GetFarthestSlot(Cell, Middle, out float FarthestDistance);
                if (GetSquareDistance(Light, Middle) >= FarthestDistance)
                {
                    return;
                }
            }

            ArrayNumber[Cell * LampsPerCell + Slot] = Convert.ToByte(Number);
        }

        private int GetFarthestSlot(int Cell, Vector2 Middle, out float FarthestDistance)
        {
            int Farthest = 0;
            FarthestDistance = -1f;
            for (int S = 0; S < LampsPerCell; S++)
            {
                float Distance = GetSquareDistance(ArrayTexel[ArrayNumber[Cell * LampsPerCell + S] - 1], Middle);
                if (Distance > FarthestDistance)
                {
                    FarthestDistance = Distance;
                    Farthest = S;
                }
            }

            return Farthest;
        }

        private float GetSquareDistance(Vector4 Light, Vector2 Middle)
        {
            Vector2 Away = new Vector2(Light.X, Light.Z) - Corner - Middle;
            float Above = (Light.Y - EyeHeight) * HeightWeight;
            return Away.X * Away.X + Away.Y * Away.Y + Above * Above;
        }

        public void Send(GraphicsDevice Device)
        {
            for (int C = 0; C < ArrayHeldCount.Length; C++)
            {
                Vector4 Packed = Vector4.Zero;
                if (ArrayHeldCount[C] > 0)
                {
                    int First = C * LampsPerCell;
                    Packed = new Vector4(PackNumbers(First), PackNumbers(First + NumbersPerValue), PackNumbers(First + NumbersPerValue * 2), PackNumbers(First + NumbersPerValue * 3));
                }

                ArrayTexel[LampRows * TextureWidth + C] = Packed;
            }

            if (Texture == null || Texture.IsDisposed || Texture.GraphicsDevice != Device)
            {
                Texture = new Texture2D(Device, TextureWidth, TextureHeight, false, SurfaceFormat.Vector4);
            }

            Texture.SetData(ArrayTexel);
        }

        private float PackNumbers(int First)
        {
            return ArrayNumber[First] + ArrayNumber[First + 1] * 256 + ArrayNumber[First + 2] * 65536;
        }

        public void Apply(Effect Shade)
        {
            Shade.Parameters["LampCorner"].SetValue(Corner);
            Shade.Parameters["LampCellSize"].SetValue(CellSize);
            Shade.Parameters["LampSideCells"].SetValue(Convert.ToSingle(SideCells));
            Shade.Parameters["LampTableSize"].SetValue(new Vector2(TextureWidth, TextureHeight));
            Shade.Parameters["LampTable"].SetValue(Texture);
        }
    }
}
