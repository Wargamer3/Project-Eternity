using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground past the loaded chunks, drawn from the horizon sheet's samples. A quadtree of square patches covers the sheet. Every
    // patch is the same grid of cells and the patches nearer the eye are smaller, so the ground keeps about the same detail on screen at
    // any distance. Near the end of its level's range, a patch's vertices slide onto the next coarser grid, so patches of two levels meet
    // without cracks. Height Triplanar.fx places the vertices from the samples' texture. The water over the samples is drawn on the same
    // patches, at its own level, and ends where it falls under the ground.
    public static class FarGround
    {
        const int PatchCells = 32;
        const int MaximumLevels = 16;
        // How far a level reaches, in its own patch sides, before the next level, twice as coarse, takes over. Four sides keep a patch
        // from touching a patch more than one level apart.
        const float RangeSides = 4f;
        // Where in its band of range a level's vertices start to slide onto the coarser grid.
        const float MorphStart = 0.7f;
        // A morph that never starts, for the top level, which has no coarser grid.
        const float NeverMorph = 1e30f;

        static readonly VertexDeclaration GridDeclaration;
        static readonly VertexDeclaration PatchDeclaration;
        static readonly VertexBufferBinding[] ArrayBindings;
        static readonly Vector2[] ArrayMorph;
        static readonly float[] ArrayRange;
        // Each level's patches across and deep.
        static readonly int[] ArrayPatchesAcross;
        static readonly int[] ArrayPatchesDeep;
        // Each level's lowest and highest sample under each patch, row by row.
        static readonly List<float[]> ListLowest;
        static readonly List<float[]> ListHighest;
        static int CountX;
        static int CountZ;
        static float OriginX;
        static float OriginZ;
        static float StepX;
        static float StepZ;
        static float[] ArrayHeights;
        static Color[] ArrayPaint;
        static float[] ArrayWaterLevel;
        // Whether any sample has water over its ground.
        static bool HasWater;
        static int LevelCount;
        static bool Held;
        static bool TexturesStale;
        static VertexBuffer GridVertices;
        static IndexBuffer GridIndices;
        static DynamicVertexBuffer PatchBuffer;
        static Texture2D HeightTexture;
        static Texture2D PaintTexture;
        static Texture2D WaterTexture;
        // The canopy's shade when the canopy has none: open ground everywhere.
        static Texture2D OpenShade;
        // The patches chosen for this frame: the lowest corner across the ground, and the level.
        static Vector3[] ArrayPatches;
        static int PatchCount;
        // The eye and the view the patches are chosen for, across the ground's absolute frame.
        static Vector3 SelectionEye;
        static BoundingFrustum SelectionSight;
        static Vector3 SelectionShift;

        static FarGround()
        {
            GridDeclaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0));
            PatchDeclaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 1));
            ArrayBindings = new VertexBufferBinding[2];
            ArrayMorph = new Vector2[MaximumLevels];
            ArrayRange = new float[MaximumLevels];
            ArrayPatchesAcross = new int[MaximumLevels];
            ArrayPatchesDeep = new int[MaximumLevels];
            ListLowest = new List<float[]>();
            ListHighest = new List<float[]>();
            ArrayPatches = new Vector3[256];
        }

        // Takes the sheet's samples: Wide by Deep, from AtX and AtZ, Across and Along apart. The textures follow at the next draw.
        public static void Hold(int Wide, int Deep, float AtX, float AtZ, float Across, float Along, float[] Heights, Color[] Paint, float[] WaterLevels)
        {
            CountX = Wide;
            CountZ = Deep;
            OriginX = AtX;
            OriginZ = AtZ;
            StepX = Across;
            StepZ = Along;
            ArrayHeights = Heights;
            ArrayPaint = Paint;
            ArrayWaterLevel = WaterLevels;
            Held = true;
            FindWater();
            BuildLevels();
            TexturesStale = true;
        }

        // The sheet changed some of its samples in place. The patches' bounds follow now, and the textures at the next draw.
        public static void MarkSamplesChanged()
        {
            if (!Held)
            {
                return;
            }

            FindWater();
            BuildBounds();
            TexturesStale = true;
        }

        static void FindWater()
        {
            HasWater = false;
            for (int S = 0; S < ArrayHeights.Length; S++)
            {
                if (ArrayWaterLevel[S] > ArrayHeights[S])
                {
                    HasWater = true;
                    return;
                }
            }
        }

        public static void Release()
        {
            Held = false;
            ReleaseTextures();
            if (GridVertices != null)
            {
                GridVertices.Dispose();
                GridVertices = null;
            }

            if (GridIndices != null)
            {
                GridIndices.Dispose();
                GridIndices = null;
            }

            if (PatchBuffer != null)
            {
                PatchBuffer.Dispose();
                PatchBuffer = null;
            }

            if (OpenShade != null)
            {
                OpenShade.Dispose();
                OpenShade = null;
            }
        }

        // Draws the far ground with the sheet's plain shading. Origin is the render frame's offset from the ground's absolute frame.
        public static void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint)
        {
            if (!Held)
            {
                return;
            }

            Effect SheetEffect = HeightDraw.BindSheet(Device, View, Projection, Origin, FogStart, FogSpan, FogTint, Vector3.One, true);
            if (SheetEffect == null)
            {
                return;
            }

            EnsureResources(Device);
            SelectPatches(View, Projection, Origin);
            if (PatchCount == 0)
            {
                return;
            }

            UploadPatches(Device);
            Device.BlendState = BlendState.Opaque;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            Vector4 ShadeFrame;
            Texture2D CanopyShade = ForestCanopy.GetShadeTexture(Device, out ShadeFrame);
            if (CanopyShade == null)
            {
                CanopyShade = OpenShade;
                ShadeFrame = Vector4.Zero;
            }

            SheetEffect.Parameters["FarHeight"].SetValue(HeightTexture);
            SheetEffect.Parameters["FarPaint"].SetValue(PaintTexture);
            SheetEffect.Parameters["CanopyShade"].SetValue(CanopyShade);
            SheetEffect.Parameters["CanopyShadeFrame"].SetValue(ShadeFrame);
            SheetEffect.Parameters["FarSheet"].SetValue(new Vector4(OriginX - StepX * 0.5f, OriginZ - StepZ * 0.5f, 1f / (StepX * CountX), 1f / (StepZ * CountZ)));
            SheetEffect.Parameters["FarBounds"].SetValue(new Vector4(OriginX, OriginZ, OriginX + StepX * (CountX - 1), OriginZ + StepZ * (CountZ - 1)));
            SheetEffect.Parameters["FarGridCells"].SetValue(Convert.ToSingle(PatchCells));
            SheetEffect.Parameters["FarLeaf"].SetValue(new Vector2(StepX * PatchCells, StepZ * PatchCells));
            SheetEffect.Parameters["FarMorph"].SetValue(ArrayMorph);
            // The ground reads the water's level too, to soak what lies under it.
            SheetEffect.Parameters["FarWater"].SetValue(WaterTexture);
            SheetEffect.CurrentTechnique = SheetEffect.Techniques["FarGround"];
            ArrayBindings[0] = new VertexBufferBinding(GridVertices, 0, 0);
            ArrayBindings[1] = new VertexBufferBinding(PatchBuffer, 0, 1);
            Device.SetVertexBuffers(ArrayBindings);
            Device.Indices = GridIndices;
            foreach (EffectPass ActivePass in SheetEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, 0, PatchCells * PatchCells * 2, PatchCount);
            }

            if (HasWater)
            {
                SheetEffect.CurrentTechnique = SheetEffect.Techniques["FarWater"];
                foreach (EffectPass ActivePass in SheetEffect.CurrentTechnique.Passes)
                {
                    ActivePass.Apply();
                    Device.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, 0, PatchCells * PatchCells * 2, PatchCount);
                }
            }

            Device.SetVertexBuffer(null);
        }

        // Gives the sea's horizon mesh the far ground's heights, so the sea past the loaded chunks knows its depth. FarBed stays 0
        // before the far ground holds its samples.
        public static void BindSeaBed(Effect OceanEffect)
        {
            if (!Held || HeightTexture == null)
            {
                OceanEffect.Parameters["FarBed"].SetValue(0f);
                return;
            }

            OceanEffect.Parameters["FarHeight"].SetValue(HeightTexture);
            OceanEffect.Parameters["FarSheet"].SetValue(new Vector4(OriginX - StepX * 0.5f, OriginZ - StepZ * 0.5f, 1f / (StepX * CountX), 1f / (StepZ * CountZ)));
            OceanEffect.Parameters["FarBounds"].SetValue(new Vector4(OriginX, OriginZ, OriginX + StepX * (CountX - 1), OriginZ + StepZ * (CountZ - 1)));
            OceanEffect.Parameters["GroundShift"].SetValue(new Vector2(Convert.ToSingle(WorldAnchor.X), Convert.ToSingle(WorldAnchor.Z)));
            OceanEffect.Parameters["FarBed"].SetValue(1f);
        }

        // The patch levels, from the smallest patches up to one patch over the whole sheet, and each level's range and morph.
        static void BuildLevels()
        {
            int LeafAcross = Math.Max(1, (CountX - 2) / PatchCells + 1);
            int LeafDeep = Math.Max(1, (CountZ - 2) / PatchCells + 1);
            float LeafSide = Math.Max(StepX, StepZ) * PatchCells;
            LevelCount = 0;
            while (LevelCount < MaximumLevels)
            {
                ArrayPatchesAcross[LevelCount] = (LeafAcross + (1 << LevelCount) - 1) >> LevelCount;
                ArrayPatchesDeep[LevelCount] = (LeafDeep + (1 << LevelCount) - 1) >> LevelCount;
                ArrayRange[LevelCount] = LeafSide * (1 << LevelCount) * RangeSides;
                LevelCount++;
                if (ArrayPatchesAcross[LevelCount - 1] == 1 && ArrayPatchesDeep[LevelCount - 1] == 1)
                {
                    break;
                }
            }

            for (int L = 0; L < MaximumLevels; L++)
            {
                if (L >= LevelCount - 1)
                {
                    ArrayMorph[L] = new Vector2(NeverMorph, 0f);
                    continue;
                }

                float Inner = 0f;
                if (L > 0)
                {
                    Inner = ArrayRange[L - 1];
                }

                float Start = Inner + (ArrayRange[L] - Inner) * MorphStart;
                ArrayMorph[L] = new Vector2(Start, 1f / (ArrayRange[L] - Start));
            }

            BuildBounds();
        }

        // Each patch's lowest and highest sample, the smallest patches from the samples and the others from their four children.
        static void BuildBounds()
        {
            ListLowest.Clear();
            ListHighest.Clear();
            for (int L = 0; L < LevelCount; L++)
            {
                int Across = ArrayPatchesAcross[L];
                int Deep = ArrayPatchesDeep[L];
                float[] ArrayLowest = new float[Across * Deep];
                float[] ArrayHighest = new float[Across * Deep];
                for (int P = 0; P < ArrayLowest.Length; P++)
                {
                    ArrayLowest[P] = float.MaxValue;
                    ArrayHighest[P] = float.MinValue;
                }

                ListLowest.Add(ArrayLowest);
                ListHighest.Add(ArrayHighest);
            }

            float[] ArrayLeafLowest = ListLowest[0];
            float[] ArrayLeafHighest = ListHighest[0];
            int LeafAcross = ArrayPatchesAcross[0];
            for (int Z = 0; Z < CountZ; Z++)
            {
                // A sample on a patch's edge belongs to both patches.
                int FirstRow = Math.Min(Z / PatchCells, ArrayPatchesDeep[0] - 1);
                int LastRow = FirstRow;
                if (Z % PatchCells == 0 && Z > 0)
                {
                    FirstRow = Z / PatchCells - 1;
                    LastRow = Math.Min(Z / PatchCells, ArrayPatchesDeep[0] - 1);
                }

                for (int X = 0; X < CountX; X++)
                {
                    int FirstColumn = Math.Min(X / PatchCells, LeafAcross - 1);
                    int LastColumn = FirstColumn;
                    if (X % PatchCells == 0 && X > 0)
                    {
                        FirstColumn = X / PatchCells - 1;
                        LastColumn = Math.Min(X / PatchCells, LeafAcross - 1);
                    }

                    float Height = ArrayHeights[Z * CountX + X];
                    for (int R = FirstRow; R <= LastRow; R++)
                    {
                        for (int C = FirstColumn; C <= LastColumn; C++)
                        {
                            int Patch = R * LeafAcross + C;
                            ArrayLeafLowest[Patch] = Math.Min(ArrayLeafLowest[Patch], Height);
                            ArrayLeafHighest[Patch] = Math.Max(ArrayLeafHighest[Patch], Height);
                        }
                    }
                }
            }

            for (int L = 1; L < LevelCount; L++)
            {
                float[] ArrayChildLowest = ListLowest[L - 1];
                float[] ArrayChildHighest = ListHighest[L - 1];
                int ChildAcross = ArrayPatchesAcross[L - 1];
                for (int Z = 0; Z < ArrayPatchesDeep[L - 1]; Z++)
                {
                    for (int X = 0; X < ChildAcross; X++)
                    {
                        int Child = Z * ChildAcross + X;
                        int Patch = (Z / 2) * ArrayPatchesAcross[L] + X / 2;
                        ListLowest[L][Patch] = Math.Min(ListLowest[L][Patch], ArrayChildLowest[Child]);
                        ListHighest[L][Patch] = Math.Max(ListHighest[L][Patch], ArrayChildHighest[Child]);
                    }
                }
            }
        }

        static void SelectPatches(Matrix View, Matrix Projection, Vector3 Origin)
        {
            PatchCount = 0;
            SelectionShift = Origin;
            SelectionEye = Matrix.Invert(View).Translation - Origin;
            SelectionSight = new BoundingFrustum(View * Projection);
            int Top = LevelCount - 1;
            for (int Z = 0; Z < ArrayPatchesDeep[Top]; Z++)
            {
                for (int X = 0; X < ArrayPatchesAcross[Top]; X++)
                {
                    SelectPatch(Top, X, Z);
                }
            }
        }

        // Keeps the patch whole when it is the smallest, or when it lies beyond the next finer level's range. Otherwise its children
        // take its place.
        static void SelectPatch(int Level, int X, int Z)
        {
            float SideX = StepX * PatchCells * (1 << Level);
            float SideZ = StepZ * PatchCells * (1 << Level);
            int Patch = Z * ArrayPatchesAcross[Level] + X;
            Vector3 Lowest = new Vector3(OriginX + X * SideX, ListLowest[Level][Patch], OriginZ + Z * SideZ);
            Vector3 Highest = new Vector3(Math.Min(Lowest.X + SideX, OriginX + StepX * (CountX - 1)), ListHighest[Level][Patch], Math.Min(Lowest.Z + SideZ, OriginZ + StepZ * (CountZ - 1)));
            if (SelectionSight.Contains(new BoundingBox(Lowest + SelectionShift, Highest + SelectionShift)) == ContainmentType.Disjoint)
            {
                return;
            }

            if (Level == 0 || Vector3.Distance(SelectionEye, Vector3.Clamp(SelectionEye, Lowest, Highest)) > ArrayRange[Level - 1])
            {
                AddPatch(new Vector3(Lowest.X, Lowest.Z, Level));
                return;
            }

            for (int R = Z * 2; R < Math.Min(Z * 2 + 2, ArrayPatchesDeep[Level - 1]); R++)
            {
                for (int C = X * 2; C < Math.Min(X * 2 + 2, ArrayPatchesAcross[Level - 1]); C++)
                {
                    SelectPatch(Level - 1, C, R);
                }
            }
        }

        static void AddPatch(Vector3 Patch)
        {
            if (PatchCount == ArrayPatches.Length)
            {
                Array.Resize(ref ArrayPatches, ArrayPatches.Length * 2);
            }

            ArrayPatches[PatchCount] = Patch;
            PatchCount++;
        }

        static void UploadPatches(GraphicsDevice Device)
        {
            if (PatchBuffer == null || PatchBuffer.VertexCount < PatchCount)
            {
                if (PatchBuffer != null)
                {
                    PatchBuffer.Dispose();
                }

                PatchBuffer = new DynamicVertexBuffer(Device, PatchDeclaration, ArrayPatches.Length, BufferUsage.WriteOnly);
            }

            PatchBuffer.SetData(ArrayPatches, 0, PatchCount, SetDataOptions.Discard);
        }

        static void EnsureResources(GraphicsDevice Device)
        {
            if (GridVertices != null && GridVertices.GraphicsDevice != Device)
            {
                Release();
                Held = true;
                TexturesStale = true;
            }

            if (GridVertices == null)
            {
                BuildGrid(Device);
            }

            if (OpenShade == null)
            {
                OpenShade = new Texture2D(Device, 1, 1, false, SurfaceFormat.Single);
                OpenShade.SetData(new float[] { 1f });
            }

            if (TexturesStale)
            {
                BuildTextures(Device);
            }
        }

        static void BuildGrid(GraphicsDevice Device)
        {
            int Side = PatchCells + 1;
            Vector2[] ArrayGrid = new Vector2[Side * Side];
            for (int Z = 0; Z < Side; Z++)
            {
                for (int X = 0; X < Side; X++)
                {
                    ArrayGrid[Z * Side + X] = new Vector2(X, Z);
                }
            }

            short[] ArrayFaces = new short[PatchCells * PatchCells * 6];
            int Write = 0;
            for (int Z = 0; Z < PatchCells; Z++)
            {
                for (int X = 0; X < PatchCells; X++)
                {
                    int Corner = Z * Side + X;
                    ArrayFaces[Write++] = Convert.ToInt16(Corner);
                    ArrayFaces[Write++] = Convert.ToInt16(Corner + Side);
                    ArrayFaces[Write++] = Convert.ToInt16(Corner + 1);
                    ArrayFaces[Write++] = Convert.ToInt16(Corner + 1);
                    ArrayFaces[Write++] = Convert.ToInt16(Corner + Side);
                    ArrayFaces[Write++] = Convert.ToInt16(Corner + Side + 1);
                }
            }

            GridVertices = new VertexBuffer(Device, GridDeclaration, ArrayGrid.Length, BufferUsage.WriteOnly);
            GridVertices.SetData(ArrayGrid);
            GridIndices = new IndexBuffer(Device, IndexElementSize.SixteenBits, ArrayFaces.Length, BufferUsage.WriteOnly);
            GridIndices.SetData(ArrayFaces);
        }

        // The samples' textures, each mip the average of four texels of the one before.
        static void BuildTextures(GraphicsDevice Device)
        {
            TexturesStale = false;
            ReleaseTextures();
            HeightTexture = new Texture2D(Device, CountX, CountZ, true, SurfaceFormat.Single);
            PaintTexture = new Texture2D(Device, CountX, CountZ, true, SurfaceFormat.Color);
            WaterTexture = new Texture2D(Device, CountX, CountZ, true, SurfaceFormat.Single);
            float[] ArrayLevelHeights = ArrayHeights;
            Color[] ArrayLevelPaint = ArrayPaint;
            float[] ArrayLevelWater = ArrayWaterLevel;
            int Width = CountX;
            int Height = CountZ;
            for (int L = 0; L < HeightTexture.LevelCount; L++)
            {
                if (L > 0)
                {
                    int Narrower = Math.Max(1, Width / 2);
                    int Shorter = Math.Max(1, Height / 2);
                    ArrayLevelHeights = HalveHeights(ArrayLevelHeights, Width, Height, Narrower, Shorter);
                    ArrayLevelPaint = HalvePaint(ArrayLevelPaint, Width, Height, Narrower, Shorter);
                    ArrayLevelWater = HalveHeights(ArrayLevelWater, Width, Height, Narrower, Shorter);
                    Width = Narrower;
                    Height = Shorter;
                }

                HeightTexture.SetData(L, null, ArrayLevelHeights, 0, Width * Height);
                PaintTexture.SetData(L, null, ArrayLevelPaint, 0, Width * Height);
                WaterTexture.SetData(L, null, ArrayLevelWater, 0, Width * Height);
            }
        }

        static float[] HalveHeights(float[] ArraySource, int Width, int Height, int Narrower, int Shorter)
        {
            float[] ArrayHalf = new float[Narrower * Shorter];
            for (int Z = 0; Z < Shorter; Z++)
            {
                int Top = Math.Min(Z * 2, Height - 1) * Width;
                int Bottom = Math.Min(Z * 2 + 1, Height - 1) * Width;
                for (int X = 0; X < Narrower; X++)
                {
                    int Left = Math.Min(X * 2, Width - 1);
                    int Right = Math.Min(X * 2 + 1, Width - 1);
                    ArrayHalf[Z * Narrower + X] = (ArraySource[Top + Left] + ArraySource[Top + Right] + ArraySource[Bottom + Left] + ArraySource[Bottom + Right]) * 0.25f;
                }
            }

            return ArrayHalf;
        }

        static Color[] HalvePaint(Color[] ArraySource, int Width, int Height, int Narrower, int Shorter)
        {
            Color[] ArrayHalf = new Color[Narrower * Shorter];
            for (int Z = 0; Z < Shorter; Z++)
            {
                int Top = Math.Min(Z * 2, Height - 1) * Width;
                int Bottom = Math.Min(Z * 2 + 1, Height - 1) * Width;
                for (int X = 0; X < Narrower; X++)
                {
                    int Left = Math.Min(X * 2, Width - 1);
                    int Right = Math.Min(X * 2 + 1, Width - 1);
                    Vector4 Sum = ArraySource[Top + Left].ToVector4() + ArraySource[Top + Right].ToVector4() + ArraySource[Bottom + Left].ToVector4() + ArraySource[Bottom + Right].ToVector4();
                    ArrayHalf[Z * Narrower + X] = new Color(Sum * 0.25f);
                }
            }

            return ArrayHalf;
        }

        static void ReleaseTextures()
        {
            if (HeightTexture != null)
            {
                HeightTexture.Dispose();
                HeightTexture = null;
            }

            if (PaintTexture != null)
            {
                PaintTexture.Dispose();
                PaintTexture = null;
            }

            if (WaterTexture != null)
            {
                WaterTexture.Dispose();
                WaterTexture = null;
            }
        }
    }
}
