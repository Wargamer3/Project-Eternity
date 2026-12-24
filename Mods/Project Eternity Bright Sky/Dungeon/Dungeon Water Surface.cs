using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town map's rippling water (CWater, CEditGround::StepWater and DrawWaterSurface): two height fields stepped by the wave equation, a cell
    /// pushed each frame by each WATER_SHAKE line, drawn as a grid that shows the picture drawn so far, each vertex taking it from where it
    /// lands on the screen moved by the ripple's slope. It tests the depth without writing it and is not fogged.
    /// </summary>
    public class DungeonWaterSurface
    {
        public const float FollowAhead = 50f;
        public const float FieldWidth = 640f;
        public const float FieldLines = 224f;
        private const float FullColor = 128f;
        private const float NearestDepth = 0.0001f;

        public readonly DungeonWaterSurfaceInfo Info;
        public bool IsDrawn;

        /// <summary>
        /// Left out for now by a scene of the scene editor.
        /// </summary>
        public bool IsHiddenByScene;

        /// <summary>
        /// Its number among the map's built surfaces (the cfg's order), which _DRAW_WATER_SURFACE names.
        /// </summary>
        public int SurfaceIndex;

        /// <summary>
        /// A surface of a placed part (DrawWaterSurface's owner branch): it stands at the part's place plus its offset, turned with it, and is
        /// drawn only while the part stands, its named object shows and the clip point keeps it.
        /// </summary>
        public bool HasOwner;
        public bool IsOwnerShown;
        public Matrix OwnerWorld;

        private readonly float[] ArrayHeightA;
        private readonly float[] ArrayHeightB;
        private float[] ArrayHeight;
        private readonly VertexPositionColorTexture[] ArrayVertex;
        private readonly short[] ArrayIndex;
        private readonly BasicEffect WaterEffect;

        public DungeonWaterSurface(GraphicsDevice g, DungeonWaterSurfaceInfo Info)
        {
            this.Info = Info;
            IsDrawn = true;
            IsHiddenByScene = false;
            int CellCount = Info.Rows * Info.Columns;
            ArrayHeightA = new float[CellCount];
            ArrayHeightB = new float[CellCount];
            ArrayHeight = ArrayHeightA;
            ArrayVertex = new VertexPositionColorTexture[CellCount];
            ArrayIndex = CreateIndices(Info.Rows, Info.Columns);
            WaterEffect = null;
            if (g != null)
            {
                WaterEffect = new BasicEffect(g);
                WaterEffect.TextureEnabled = true;
                WaterEffect.VertexColorEnabled = true;
                WaterEffect.LightingEnabled = false;
                WaterEffect.FogEnabled = false;
                WaterEffect.World = Matrix.Identity;
            }
        }

        /// <summary>
        /// Two triangles for each cell between rows R and R + 1, columns C and C + 1 (the game's strips along each row).
        /// </summary>
        private static short[] CreateIndices(int Rows, int Columns)
        {
            if (Rows < 2 || Columns < 2)
            {
                return new short[0];
            }

            short[] ArrayNewIndex = new short[(Rows - 1) * (Columns - 1) * 6];
            int I = 0;
            for (int R = 0; R < Rows - 1; ++R)
            {
                for (int C = 0; C < Columns - 1; ++C)
                {
                    short Here = (short)(R * Columns + C);
                    short Below = (short)((R + 1) * Columns + C);
                    ArrayNewIndex[I++] = Here;
                    ArrayNewIndex[I++] = Below;
                    ArrayNewIndex[I++] = (short)(Here + 1);
                    ArrayNewIndex[I++] = (short)(Here + 1);
                    ArrayNewIndex[I++] = Below;
                    ArrayNewIndex[I++] = (short)(Below + 1);
                }
            }

            return ArrayNewIndex;
        }

        public float GetHeight(int Row, int Column)
        {
            return ArrayHeight[Column + Row * Info.Columns];
        }

        /// <summary>
        /// CWater::Shake: the cell, wrapped into the grid and kept off its edges, rises by HeightChange.
        /// </summary>
        public void Shake(int Row, int Column, float HeightChange)
        {
            Row %= Info.Rows;
            Column %= Info.Columns;
            Row = Math.Min(Math.Max(Row, 1), Info.Rows - 2);
            Column = Math.Min(Math.Max(Column, 1), Info.Columns - 2);
            ArrayHeight[Column + Row * Info.Columns] += HeightChange;
        }

        /// <summary>
        /// CWater::Hamon: the older field takes the next step of the wave equation from this one, the edges held still, and becomes this one.
        /// </summary>
        public void Hamon()
        {
            float[] ArraySource = ArrayHeight;
            float[] ArrayTarget = ArrayHeightA;
            if (ArrayHeight == ArrayHeightA)
            {
                ArrayTarget = ArrayHeightB;
            }

            ArrayHeight = ArrayTarget;
            float Speed = Info.WaveSpeed * Info.WaveSpeed;
            float Centre = 2f * (1f - 2f * Speed);
            int Columns = Info.Columns;
            for (int R = 1; R < Info.Rows - 1; ++R)
            {
                for (int C = 1; C < Columns - 1; ++C)
                {
                    int Index = C + R * Columns;
                    float Cell = ArraySource[Index];
                    float Around = ArraySource[Index - Columns] + (ArraySource[Index - 1] + ArraySource[Index + 1] + ArraySource[Index + Columns]);
                    float Previous = ArrayTarget[Index];
                    ArrayTarget[Index] = Around * Speed + (Centre * Cell - Previous) - Info.Damping * (Cell - Previous);
                }
            }
        }

        /// <summary>
        /// CEditGround::StepWater, once a frame: each WATER_SHAKE line pushes its cell (a random one below 0, both picks over the rows) by its
        /// push plus a random share of its range, then the ripples spread.
        /// </summary>
        public void Step(Random GameRandom)
        {
            if (!IsDrawn || IsHiddenByScene || (HasOwner && !IsOwnerShown))
            {
                return;
            }

            foreach (Vector4 ActiveRipple in Info.ListRipple)
            {
                int Row = (int)ActiveRipple.X;
                int Column = (int)ActiveRipple.Y;
                if (Row < 0)
                {
                    Row = (int)(Info.Rows * (float)GameRandom.NextDouble());
                }

                if (Column < 0)
                {
                    Column = (int)(Info.Rows * (float)GameRandom.NextDouble());
                }

                Shake(Row, Column, ActiveRipple.Z + ActiveRipple.W * (float)GameRandom.NextDouble());
            }

            Hamon();
        }

        /// <summary>
        /// Where the surface stands: a camera-following one at the camera plus 50 ahead of it on the ground, on its Follow axes, else its
        /// offset.
        /// </summary>
        public Vector3 GetPlace(Vector3 CameraPosition, Vector3 CameraDirection)
        {
            Vector3 Place = Info.Offset;
            Vector3 Ahead = new Vector3(CameraDirection.X, 0f, CameraDirection.Z);
            if (Ahead.LengthSquared() > 0f)
            {
                Ahead.Normalize();
            }

            if (Info.ArrayFollow[0])
            {
                Place.X = CameraPosition.X + FollowAhead * Ahead.X;
            }

            if (Info.ArrayFollow[1])
            {
                Place.Y = CameraPosition.Y;
            }

            if (Info.ArrayFollow[2])
            {
                Place.Z = CameraPosition.Z + FollowAhead * Ahead.Z;
            }

            return Place;
        }

        /// <summary>
        /// The grid from CornerA: rows along X to CornerB's, columns along Z to CornerB's, each vertex past the first of its row lifted by the
        /// height of the cell before it times HeightScale, as the game lifts a cell after placing it.
        /// </summary>
        public Vector3 GetVertexPosition(int Row, int Column)
        {
            float RowStep = (Info.CornerB.X - Info.CornerA.X) / (Info.Rows - 1);
            float ColumnStep = (Info.CornerB.Z - Info.CornerA.Z) / (Info.Columns - 1);
            float Height = Info.CornerA.Y;
            if (Column > 0)
            {
                Height = ArrayHeight[Column - 1 + Row * Info.Columns] * Info.HeightScale;
            }

            return new Vector3(Info.CornerA.X + Row * RowStep, Height, Info.CornerA.Z + Column * ColumnStep);
        }

        /// <summary>
        /// How far the picture seen through a vertex moves, in the picture's share: across by the cell above's height less its own, down by its
        /// own less the next cell's (the first row reads itself as the one above).
        /// </summary>
        public Vector2 GetPictureShift(int Row, int Column)
        {
            int Here = Column + Row * Info.Columns;
            int Above = Here;
            if (Row > 0)
            {
                Above = Here - Info.Columns;
            }

            int Next = Here + 1;
            if (Next >= ArrayHeight.Length)
            {
                Next = Here;
            }

            return new Vector2(Info.Distortion * (ArrayHeight[Above] - ArrayHeight[Here]) / FieldWidth,
                Info.Distortion * (ArrayHeight[Here] - ArrayHeight[Next]) / FieldLines);
        }

        /// <summary>
        /// The surface over what is drawn so far, Picture being a copy of it.
        /// </summary>
        public void Draw(GraphicsDevice g, Matrix View, Matrix Projection, Vector3 CameraPosition, Vector3 CameraDirection, Texture2D Picture)
        {
            if (!IsDrawn || IsHiddenByScene || WaterEffect == null || ArrayIndex.Length == 0 || Picture == null || (HasOwner && !IsOwnerShown))
            {
                return;
            }

            Matrix World = Matrix.CreateTranslation(GetPlace(CameraPosition, CameraDirection));
            if (HasOwner)
            {
                World = OwnerWorld;
            }
            Matrix WorldViewProjection = World * View * Projection;
            Color VertexColor = new Color(Vector3.Clamp(Info.Color / FullColor, Vector3.Zero, Vector3.One));
            for (int R = 0; R < Info.Rows; ++R)
            {
                for (int C = 0; C < Info.Columns; ++C)
                {
                    Vector3 Position = GetVertexPosition(R, C);
                    Vector4 Clip = Vector4.Transform(new Vector4(Position, 1f), WorldViewProjection);
                    float Depth = Math.Max(Clip.W, NearestDepth);
                    Vector2 PictureSpot = new Vector2(Clip.X / Depth * 0.5f + 0.5f, 0.5f - Clip.Y / Depth * 0.5f) + GetPictureShift(R, C);
                    ArrayVertex[C + R * Info.Columns] = new VertexPositionColorTexture(Position, VertexColor, PictureSpot);
                }
            }

            BlendState OldBlend = g.BlendState;
            DepthStencilState OldDepth = g.DepthStencilState;
            RasterizerState OldRasterizer = g.RasterizerState;
            SamplerState OldSampler = g.SamplerStates[0];
            g.BlendState = BlendState.Opaque;
            g.DepthStencilState = DepthStencilState.DepthRead;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearClamp;
            WaterEffect.World = World;
            WaterEffect.View = View;
            WaterEffect.Projection = Projection;
            WaterEffect.Texture = Picture;
            foreach (EffectPass ActivePass in WaterEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                g.DrawUserIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, ArrayVertex, 0, ArrayVertex.Length, ArrayIndex, 0,
                    ArrayIndex.Length / 3);
            }

            g.BlendState = OldBlend;
            g.DepthStencilState = OldDepth;
            g.RasterizerState = OldRasterizer;
            g.SamplerStates[0] = OldSampler;
        }

        public void Dispose()
        {
            if (WaterEffect != null)
            {
                WaterEffect.Dispose();
            }
        }
    }
}
