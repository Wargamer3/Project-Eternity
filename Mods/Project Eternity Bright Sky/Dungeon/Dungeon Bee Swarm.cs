using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// InitBee and DrawBee: a character whose frames are all hidden and drawn as a swarm instead, the King's Curse's spirit (the boss floor's
    /// second monster, CMonstorUnit's slot 1 on the Sun and Moon Temple's floor 18) and the intro's character of _INIT_BEE. From the model's third
    /// frame on, 15 sprites of c15a03 stand on the line from each frame's parent to it, evenly from the parent, 7 wide (set3DCellModel). Each
    /// cycles through the six 64-texel cells of its row, one of the picture's two drawn at random, by 0.2 a draw from a random start, back to the
    /// first past the fifth. They take their colour away from what is behind them (alpha a=2, b=0, c=0, d=1: Cd - Cs x As) and test the depth
    /// without writing it. The game's frames are the model's nodes after the file's root, node 0, so its frame 2 is node 3.
    /// </summary>
    public class DungeonBeeSwarm
    {
        public const string PictureName = "c15a03";
        public const string PicturePackPath = "dun/monstor/c15a";
        public const int SpritesPerFrame = 15;

        private const int FirstFrame = 2;
        private const int RootNodeCount = 1;
        private const float SpriteSize = 7f;
        private const int CellTexels = 64;
        private const int RowCount = 2;
        private const float PhaseCount = 6f;
        private const float PhaseStep = 0.2f;
        private const float LastPhase = 5f;

        private readonly float[] ArrayPhase;
        private readonly int[] ArrayRow;

        public DungeonBeeSwarm(int NodeCount, Random GameRandom)
        {
            int FrameCount = Math.Max(0, NodeCount - RootNodeCount);
            ArrayPhase = new float[FrameCount * SpritesPerFrame];
            ArrayRow = new int[FrameCount * SpritesPerFrame];
            for (int B = 0; B < ArrayPhase.Length; ++B)
            {
                ArrayPhase[B] = PhaseCount * (float)GameRandom.NextDouble();
                ArrayRow[B] = GameRandom.Next(RowCount);
            }
        }

        public int SpriteCount
        {
            get
            {
                return ArrayPhase.Length;
            }
        }

        /// <summary>
        /// The texels a sprite shows: DrawBee gives set3DCellModel the cell's far corner (64 past its phase's column and row) where the size goes,
        /// so the sprite spans from the cell's corner to twice it plus 64, the picture repeating past its edges at its power-of-two size.
        /// </summary>
        public Rectangle GetCell(int Bee)
        {
            int X = (int)ArrayPhase[Bee] * CellTexels;
            int Y = ArrayRow[Bee] * CellTexels;
            return new Rectangle(X, Y, X + CellTexels, Y + CellTexels);
        }

        /// <summary>
        /// The picture as the GS holds it: its texels in a texture of the next powers of two (TW, TH), the rest clear, so that the cells past
        /// its edges repeat at the same place as the game's.
        /// </summary>
        public static Texture2D CreateSheet(GraphicsDevice g, Texture2D Picture)
        {
            int Width = GetPowerOfTwo(Picture.Width);
            int Height = GetPowerOfTwo(Picture.Height);
            Color[] ArrayPictureTexel = new Color[Picture.Width * Picture.Height];
            Picture.GetData(ArrayPictureTexel);
            Color[] ArrayTexel = new Color[Width * Height];
            for (int Y = 0; Y < Picture.Height; ++Y)
            {
                for (int X = 0; X < Picture.Width; ++X)
                {
                    ArrayTexel[Y * Width + X] = ArrayPictureTexel[Y * Picture.Width + X];
                }
            }

            Texture2D Sheet = new Texture2D(g, Width, Height);
            Sheet.SetData(ArrayTexel);
            return Sheet;
        }

        public static int GetPowerOfTwo(int Size)
        {
            int PowerOfTwo = 1;
            while (PowerOfTwo < Size)
            {
                PowerOfTwo *= 2;
            }

            return PowerOfTwo;
        }

        /// <summary>
        /// One draw: the sprites on the posed model's frames at World, each stepped to its next phase.
        /// </summary>
        public void Draw(GraphicsDevice g, BillboardSprite Billboard, Matrix View, Matrix Projection, CharacterModel PosedModel, Matrix World, Texture2D Sheet)
        {
            int Bee = 0;
            for (int N = FirstFrame + RootNodeCount; N < PosedModel.NodeCount; ++N)
            {
                int ParentIndex = PosedModel.GetNodeParent(N);
                if (ParentIndex < 0)
                {
                    continue;
                }

                Vector3 ParentPosition = Vector3.Transform(Vector3.Zero, PosedModel.GetNodeMatrix(ParentIndex) * World);
                Vector3 FramePosition = Vector3.Transform(Vector3.Zero, PosedModel.GetNodeMatrix(N) * World);
                for (int S = 0; S < SpritesPerFrame && Bee < ArrayPhase.Length; ++S)
                {
                    if (Sheet != null)
                    {
                        Vector3 Position = Vector3.Lerp(ParentPosition, FramePosition, S / (float)SpritesPerFrame);
                        Billboard.DrawSubtracted(g, View, Projection, Position, SpriteSize, Sheet, GetCell(Bee));
                    }

                    Step(Bee);
                    ++Bee;
                }
            }
        }

        public void Step(int Bee)
        {
            ArrayPhase[Bee] += PhaseStep;
            if (ArrayPhase[Bee] > LastPhase)
            {
                ArrayPhase[Bee] = 0f;
            }
        }
    }
}
