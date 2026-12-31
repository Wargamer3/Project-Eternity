using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground of a landscape past the loaded chunks, drawn from its samples: those of the horizon sheet for the map. A quadtree of square patches covers the sheet. Every
    // patch is the same grid of cells and the patches nearer the eye are smaller, so the ground keeps about the same detail on screen at
    // any distance. Near the end of its level's range, a patch's vertices slide onto the next coarser grid, so patches of two levels meet
    // without cracks. Height Triplanar.fx places the vertices from the samples' texture. The water over the samples is drawn on the same
    // patches, at its own level, and ends where it falls under the ground.
    public sealed class FarGround
    {
        // How many looks of water Height Triplanar.fx has room for.
        // How many samples past its shore a water's surface is carried on, so four levels of the sheet read it flat.
        const int ShoreReach = 12;
        // The wet share of a coarse texel that keeps its water, and how deep it then shows at the least.
        const float WetEnough = 0.35f;
        const float NarrowDepth = 12f;
        const int PatchCells = 32;
        const int MaximumLevels = 16;
        // The shortest a level reaches, in its own patch sides, before the next level, twice as coarse, takes over. Four sides keep a patch
        // from touching a patch more than one level apart.
        const float ShortestRangeSides = 4f;
        // Where in its band of range a level's vertices start to slide onto the coarser grid.
        const float MorphStart = 0.7f;
        // A morph that never starts, for the top level, which has no coarser grid.
        const float NeverMorph = 1e30f;

        static readonly VertexDeclaration GridDeclaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0));
        static readonly VertexDeclaration PatchDeclaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.TextureCoordinate, 1));
        // How far a level of this sheet reaches, in its own patch sides.
        readonly float RangeSides;
        // How Height Triplanar.fx draws it: a sheet can have places without ground, where its paint is empty.
        readonly string Technique;
        readonly VertexBufferBinding[] ArrayBindings;
        readonly Vector2[] ArrayMorph;
        readonly float[] ArrayRange;
        // Each level's patches across and deep.
        readonly int[] ArrayPatchesAcross;
        readonly int[] ArrayPatchesDeep;
        // Each level's lowest and highest sample under each patch, row by row.
        readonly List<float[]> ListLowest;
        readonly List<float[]> ListHighest;
        int CountX;
        int CountZ;
        float OriginX;
        float OriginZ;
        float StepX;
        float StepZ;
        float[] ArrayHeights;
        Color[] ArrayPaint;
        float[] ArrayWaterLevel;
        // The look of the water at each sample, by its number. Null for a sheet whose water has none of its own.
        byte[] ArrayWaterLook;
        readonly Vector4[] ArrayShallowByLook;
        readonly Vector4[] ArrayDeepByLook;
        // The color of the current of each look over its bed, and how much of the look is that current.
        readonly Vector4[] ArrayStreamByLook;
        // The waters of the world those were taken from, and how many times they had changed.
        WorldWater HeldWater;
        int HeldWaterRevision;
        // Whether any sample has water over its ground.
        bool HasWater;
        int LevelCount;
        bool Held;
        bool TexturesStale;
        VertexBuffer GridVertices;
        IndexBuffer GridIndices;
        DynamicVertexBuffer PatchBuffer;
        Texture2D HeightTexture;
        Texture2D PaintTexture;
        Texture2D WaterTexture;
        Texture2D WaterLookTexture;
        // The canopy's shade when the canopy has none: open ground everywhere.
        Texture2D OpenShade;
        // The patches chosen for this frame: the lowest corner across the ground, and the level.
        Vector3[] ArrayPatches;
        int PatchCount;
        // The parts of the sheet, in smallest patches, that a finer ground draws this frame.
        readonly List<Rectangle> ListLeftOut;
        // The only parts of the sheet, in smallest patches, that DrawDepth draws.
        readonly List<Rectangle> ListDepthPart;
        // Writes the depth and leaves the picture as it is.
        public static readonly BlendState DepthOnly = new BlendState { ColorWriteChannels = ColorWriteChannels.None };
        // The eye and the view the patches are chosen for, across the ground's absolute frame.
        Vector3 SelectionEye;
        BoundingFrustum SelectionSight;
        Vector3 SelectionShift;

        public FarGround()
            : this(ShortestRangeSides, "FarGround")
        {
        }

        public FarGround(float RangeSides)
            : this(RangeSides, "FarGround")
        {
        }

        FarGround(float RangeSides, string Technique)
        {
            this.RangeSides = RangeSides;
            this.Technique = Technique;
            ArrayBindings = new VertexBufferBinding[2];
            ArrayMorph = new Vector2[MaximumLevels];
            ArrayRange = new float[MaximumLevels];
            ArrayPatchesAcross = new int[MaximumLevels];
            ArrayPatchesDeep = new int[MaximumLevels];
            ListLowest = new List<float[]>();
            ListHighest = new List<float[]>();
            ArrayPatches = new Vector3[256];
            ListLeftOut = new List<Rectangle>();
            ListDepthPart = new List<Rectangle>();
            ArrayShallowByLook = new Vector4[WorldWater.MostLooks];
            ArrayDeepByLook = new Vector4[WorldWater.MostLooks];
            ArrayStreamByLook = new Vector4[WorldWater.MostLooks];
        }

        // Takes the colors of the waters of the open world, again once one of them changes.
        void HoldWaterColors(GraphicsDevice Device)
        {
            WorldWater Water = WorldWater.GetCurrent();
            if (Water == HeldWater && Water.Revision == HeldWaterRevision)
            {
                return;
            }

            HeldWater = Water;
            HeldWaterRevision = Water.Revision;
            GroundPictures Pictures = LifeSimRenderResources.Get(Device).Grounds;
            for (int L = 0; L < Water.ListLook.Count; L++)
            {
                WaterLook Look = Water.ListLook[L];
                ArrayShallowByLook[L] = new Vector4(Look.Shallow, Look.BankFroth);
                ArrayDeepByLook[L] = new Vector4(Look.Deep, Look.BrokenLight);
                // From far away, the thin layers of a stream only lighten its bed a little.
                Vector3 BedColor = Pictures.GetAverageColor(Look.Bed) * 1.1f + new Vector3(0.015f);
                ArrayStreamByLook[L] = new Vector4(Vector3.Lerp(Look.Shallow, BedColor, Look.BedShare), Look.CurrentShare);
            }
        }

        // For ground with holes in it, such as islands in the open sky. The ground of the loaded chunks passes in front of it.
        public static FarGround CreateWithGaps()
        {
            return new FarGround(ShortestRangeSides, "FarIsland");
        }

        // Takes the look of the water at each sample, before Hold takes the samples.
        public void HoldWaterLooks(byte[] WaterLooks)
        {
            ArrayWaterLook = WaterLooks;
        }

        // Takes the sheet's samples: Wide by Deep, from AtX and AtZ, Across and Along apart. The textures follow at the next draw.
        public void Hold(int Wide, int Deep, float AtX, float AtZ, float Across, float Along, float[] Heights, Color[] Paint, float[] WaterLevels)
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
        public void MarkSamplesChanged()
        {
            if (!Held)
            {
                return;
            }

            FindWater();
            BuildBounds();
            TexturesStale = true;
        }

        void FindWater()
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

        public void Release()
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

        // The sheet draws everything again.
        public void ClearLeftOut()
        {
            ListLeftOut.Clear();
        }

        // Leaves the ground between two corners to a finer ground, until ClearLeftOut. Returns false when its patches do not end there.
        public bool LeaveOut(Vector2 Low, Vector2 High)
        {
            return AddPart(ListLeftOut, Low, High);
        }

        // DrawDepth draws nothing.
        public void ClearDepthParts()
        {
            ListDepthPart.Clear();
        }

        // Has DrawDepth draw the ground between two corners too, until ClearDepthParts. Returns false when its patches do not end there.
        public bool AddDepthPart(Vector2 Low, Vector2 High)
        {
            return AddPart(ListDepthPart, Low, High);
        }

        // Adds the smallest patches between two corners to a list of parts. Returns false when the patches do not end there.
        bool AddPart(List<Rectangle> ListPart, Vector2 Low, Vector2 High)
        {
            float SideX = StepX * PatchCells;
            float SideZ = StepZ * PatchCells;
            float FirstX = (Low.X - OriginX) / SideX;
            float FirstZ = (Low.Y - OriginZ) / SideZ;
            float EndX = (High.X - OriginX) / SideX;
            float EndZ = (High.Y - OriginZ) / SideZ;
            if (!IsWhole(FirstX) || !IsWhole(FirstZ) || !IsWhole(EndX) || !IsWhole(EndZ))
            {
                return false;
            }

            int Column = Convert.ToInt32(FirstX);
            int Row = Convert.ToInt32(FirstZ);
            ListPart.Add(new Rectangle(Column, Row, Convert.ToInt32(EndX) - Column, Convert.ToInt32(EndZ) - Row));
            return true;
        }

        static bool IsWhole(float Patches)
        {
            return Math.Abs(Patches - MathF.Round(Patches)) < 0.001f;
        }

        // Whether a patch covers ground left to a finer sheet.
        bool HoldsLeftOut(int Level, int X, int Z)
        {
            Rectangle Covered = new Rectangle(X << Level, Z << Level, 1 << Level, 1 << Level);
            foreach (Rectangle LeftOut in ListLeftOut)
            {
                if (LeftOut.Intersects(Covered))
                {
                    return true;
                }
            }

            return false;
        }

        // Whether a patch covers ground that DrawDepth draws.
        bool HoldsDepthPart(int Level, int X, int Z)
        {
            Rectangle Covered = new Rectangle(X << Level, Z << Level, 1 << Level, 1 << Level);
            foreach (Rectangle DepthPart in ListDepthPart)
            {
                if (DepthPart.Intersects(Covered))
                {
                    return true;
                }
            }

            return false;
        }

        // Whether all the ground a patch covers is in one part that DrawDepth draws.
        bool IsWholeDepthPart(int Level, int X, int Z)
        {
            Rectangle Covered = new Rectangle(X << Level, Z << Level, 1 << Level, 1 << Level);
            foreach (Rectangle DepthPart in ListDepthPart)
            {
                if (DepthPart.Contains(Covered))
                {
                    return true;
                }
            }

            return false;
        }

        // How far it goes along its longest side.
        public float GetSpan()
        {
            return Math.Max(StepX * Math.Max(1, CountX - 1), StepZ * Math.Max(1, CountZ - 1));
        }

        // Draws the far ground with the sheet's plain shading. Origin is the render frame's offset from the ground's absolute frame.
        public void Draw(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin, float FogStart, float FogSpan, Vector3 FogTint)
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
            SelectPatches(View, Projection, Origin, false);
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

            BindShape(SheetEffect);
            SheetEffect.Parameters["FarPaint"].SetValue(PaintTexture);
            SheetEffect.Parameters["CanopyShade"].SetValue(CanopyShade);
            SheetEffect.Parameters["CanopyShadeFrame"].SetValue(ShadeFrame);
            // The ground reads the water's level too, to soak what lies under it.
            SheetEffect.Parameters["FarWater"].SetValue(WaterTexture);
            SheetEffect.Parameters["FarWaterLook"].SetValue(WaterLookTexture);
            HoldWaterColors(Device);
            SheetEffect.Parameters["FarWaterShallow"].SetValue(ArrayShallowByLook);
            SheetEffect.Parameters["FarWaterDeep"].SetValue(ArrayDeepByLook);
            SheetEffect.Parameters["FarWaterStream"].SetValue(ArrayStreamByLook);
            SheetEffect.Parameters["FarWaterTime"].SetValue(WaterDraw.Time);
            SheetEffect.Parameters["FarZenith"].SetValue(SkyDraw.ZenithColor);
            SheetEffect.Parameters["RainWet"].SetValue(Climate.Now.WetGround);
            DrawPatches(Device, SheetEffect, Technique);
            if (HasWater)
            {
                SheetEffect.Parameters["WashMap"].SetValue(LifeSimRenderResources.Get(Device).GetSurfaceTexture("Water/Wake Froth", Color.White));
                // The far ground is already drawn under it.
                Device.BlendState = BlendState.NonPremultiplied;
                DrawPatches(Device, SheetEffect, "FarWater");
                Device.BlendState = BlendState.Opaque;
            }

            Device.SetVertexBuffer(null);
        }

        // Puts the depth parts of the ground in the depth, without color. The projection can differ from the one the ground was drawn with.
        public void DrawDepth(GraphicsDevice Device, Matrix View, Matrix Projection, Vector3 Origin)
        {
            if (!Held || ListDepthPart.Count == 0)
            {
                return;
            }

            Effect SheetEffect = HeightDraw.BindSheet(Device, View, Projection, Origin, 0f, 1f, Vector3.One, Vector3.One, true);
            if (SheetEffect == null)
            {
                return;
            }

            EnsureResources(Device);
            SelectPatches(View, Projection, Origin, true);
            if (PatchCount == 0)
            {
                return;
            }

            UploadPatches(Device);
            Device.BlendState = DepthOnly;
            Device.DepthStencilState = DepthStencilState.Default;
            Device.RasterizerState = RasterizerState.CullNone;
            BindShape(SheetEffect);
            DrawPatches(Device, SheetEffect, "FarDepth");
            Device.SetVertexBuffer(null);
        }

        // Binds what places the vertices of the patches.
        void BindShape(Effect SheetEffect)
        {
            SheetEffect.Parameters["FarHeight"].SetValue(HeightTexture);
            SheetEffect.Parameters["FarSheet"].SetValue(new Vector4(OriginX - StepX * 0.5f, OriginZ - StepZ * 0.5f, 1f / (StepX * CountX), 1f / (StepZ * CountZ)));
            SheetEffect.Parameters["FarBounds"].SetValue(new Vector4(OriginX, OriginZ, OriginX + StepX * (CountX - 1), OriginZ + StepZ * (CountZ - 1)));
            SheetEffect.Parameters["FarGridCells"].SetValue(Convert.ToSingle(PatchCells));
            SheetEffect.Parameters["FarLeaf"].SetValue(new Vector2(StepX * PatchCells, StepZ * PatchCells));
            SheetEffect.Parameters["FarMorph"].SetValue(ArrayMorph);
        }

        void DrawPatches(GraphicsDevice Device, Effect SheetEffect, string Technique)
        {
            SheetEffect.CurrentTechnique = SheetEffect.Techniques[Technique];
            ArrayBindings[0] = new VertexBufferBinding(GridVertices, 0, 0);
            ArrayBindings[1] = new VertexBufferBinding(PatchBuffer, 0, 1);
            Device.SetVertexBuffers(ArrayBindings);
            Device.Indices = GridIndices;
            foreach (EffectPass ActivePass in SheetEffect.CurrentTechnique.Passes)
            {
                ActivePass.Apply();
                Device.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, 0, PatchCells * PatchCells * 2, PatchCount);
            }
        }

        // Gives the sea's horizon mesh the far ground's heights, so the sea past the loaded chunks knows its depth. FarBed stays 0
        // before the far ground holds its samples.
        public void BindSeaBed(Effect OceanEffect)
        {
            if (!Held || HeightTexture == null)
            {
                OceanEffect.Parameters["FarBed"].SetValue(0f);
                return;
            }

            OceanEffect.Parameters["FarHeight"].SetValue(HeightTexture);
            OceanEffect.Parameters["FarWater"].SetValue(WaterTexture);
            OceanEffect.Parameters["FarSheet"].SetValue(new Vector4(OriginX - StepX * 0.5f, OriginZ - StepZ * 0.5f, 1f / (StepX * CountX), 1f / (StepZ * CountZ)));
            OceanEffect.Parameters["FarBounds"].SetValue(new Vector4(OriginX, OriginZ, OriginX + StepX * (CountX - 1), OriginZ + StepZ * (CountZ - 1)));
            OceanEffect.Parameters["GroundShift"].SetValue(new Vector2(Convert.ToSingle(WorldAnchor.X), Convert.ToSingle(WorldAnchor.Z)));
            OceanEffect.Parameters["FarBed"].SetValue(1f);
        }

        // The patch levels, from the smallest patches up to one patch over the whole sheet, and each level's range and morph.
        void BuildLevels()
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
        void BuildBounds()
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

        void SelectPatches(Matrix View, Matrix Projection, Vector3 Origin, bool OnlyDepthParts)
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
                    SelectPatch(Top, X, Z, OnlyDepthParts);
                }
            }
        }

        // Keeps the patch whole when it is the smallest, or when it lies beyond the next finer level's range. Otherwise its children
        // take its place.
        void SelectPatch(int Level, int X, int Z, bool OnlyDepthParts)
        {
            if (OnlyDepthParts && !HoldsDepthPart(Level, X, Z))
            {
                return;
            }

            float SideX = StepX * PatchCells * (1 << Level);
            float SideZ = StepZ * PatchCells * (1 << Level);
            int Patch = Z * ArrayPatchesAcross[Level] + X;
            Vector3 Lowest = new Vector3(OriginX + X * SideX, ListLowest[Level][Patch], OriginZ + Z * SideZ);
            Vector3 Highest = new Vector3(Math.Min(Lowest.X + SideX, OriginX + StepX * (CountX - 1)), ListHighest[Level][Patch], Math.Min(Lowest.Z + SideZ, OriginZ + StepZ * (CountZ - 1)));
            if (SelectionSight.Contains(new BoundingBox(Lowest + SelectionShift, Highest + SelectionShift)) == ContainmentType.Disjoint)
            {
                return;
            }

            // A patch over left out ground gives way to its children, down to the smallest ones, which are left out whole.
            bool LeavesOut = HoldsLeftOut(Level, X, Z);
            if (Level == 0 && LeavesOut)
            {
                return;
            }

            // One that goes past the depth parts gives way too.
            bool KeepsWhole = !LeavesOut && (!OnlyDepthParts || IsWholeDepthPart(Level, X, Z));
            if (Level == 0 || (KeepsWhole && Vector3.Distance(SelectionEye, Vector3.Clamp(SelectionEye, Lowest, Highest)) > ArrayRange[Level - 1]))
            {
                AddPatch(new Vector3(Lowest.X, Lowest.Z, Level));
                return;
            }

            for (int R = Z * 2; R < Math.Min(Z * 2 + 2, ArrayPatchesDeep[Level - 1]); R++)
            {
                for (int C = X * 2; C < Math.Min(X * 2 + 2, ArrayPatchesAcross[Level - 1]); C++)
                {
                    SelectPatch(Level - 1, C, R, OnlyDepthParts);
                }
            }
        }

        void AddPatch(Vector3 Patch)
        {
            if (PatchCount == ArrayPatches.Length)
            {
                Array.Resize(ref ArrayPatches, ArrayPatches.Length * 2);
            }

            ArrayPatches[PatchCount] = Patch;
            PatchCount++;
        }

        void UploadPatches(GraphicsDevice Device)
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

        void EnsureResources(GraphicsDevice Device)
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

        void BuildGrid(GraphicsDevice Device)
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
        void BuildTextures(GraphicsDevice Device)
        {
            TexturesStale = false;
            ReleaseTextures();
            HeightTexture = new Texture2D(Device, CountX, CountZ, true, SurfaceFormat.Single);
            PaintTexture = new Texture2D(Device, CountX, CountZ, true, SurfaceFormat.Color);
            WaterTexture = new Texture2D(Device, CountX, CountZ, true, SurfaceFormat.Single);
            float[] ArrayLevelHeights = ArrayHeights;
            Color[] ArrayLevelPaint = ArrayPaint;
            float[] ArrayLevelWater = CreateFlatWater();
            float[] ArrayLevelWet = CreateWetShares();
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
                    ArrayLevelWet = HalveHeights(ArrayLevelWet, Width, Height, Narrower, Shorter);
                    Width = Narrower;
                    Height = Shorter;
                }

                HeightTexture.SetData(L, null, ArrayLevelHeights, 0, Width * Height);
                PaintTexture.SetData(L, null, ArrayLevelPaint, 0, Width * Height);
                if (L == 0)
                {
                    // The samples themselves are not mixed: their water keeps its own level up to the bank.
                    WaterTexture.SetData(L, null, ArrayLevelWater, 0, Width * Height);
                }
                else
                {
                    WaterTexture.SetData(L, null, KeepNarrowWater(ArrayLevelWater, ArrayLevelHeights, ArrayLevelWet), 0, Width * Height);
                }
            }

            if (ArrayWaterLook == null)
            {
                WaterLookTexture = new Texture2D(Device, 1, 1, false, SurfaceFormat.Alpha8);
                WaterLookTexture.SetData(new byte[] { Convert.ToByte(WorldWater.Northern) });
            }
            else
            {
                WaterLookTexture = new Texture2D(Device, CountX, CountZ, false, SurfaceFormat.Alpha8);
                WaterLookTexture.SetData(CreateShoreLooks());
            }
        }

        // The look of the water at each sample. The water reaches past its last wet sample, so the dry ones beside it take its look.
        byte[] CreateShoreLooks()
        {
            byte[] ArrayShoreLook = new byte[ArrayWaterLook.Length];
            Array.Copy(ArrayWaterLook, ArrayShoreLook, ArrayShoreLook.Length);
            for (int S = 0; S < ArrayWaterLook.Length; S++)
            {
                if (ArrayWaterLevel[S] <= ArrayHeights[S])
                {
                    continue;
                }

                for (int Z = Math.Max(0, S / CountX - 1); Z <= Math.Min(CountZ - 1, S / CountX + 1); Z++)
                {
                    for (int X = Math.Max(0, S % CountX - 1); X <= Math.Min(CountX - 1, S % CountX + 1); X++)
                    {
                        int Beside = Z * CountX + X;
                        if (ArrayWaterLevel[Beside] <= ArrayHeights[Beside])
                        {
                            ArrayShoreLook[Beside] = ArrayWaterLook[S];
                        }
                    }
                }
            }

            return ArrayShoreLook;
        }

        // One for a wet sample and none for a dry one.
        float[] CreateWetShares()
        {
            float[] ArrayWet = new float[ArrayWaterLevel.Length];
            for (int S = 0; S < ArrayWet.Length; S++)
            {
                if (ArrayWaterLevel[S] > ArrayHeights[S])
                {
                    ArrayWet[S] = 1f;
                }
            }

            return ArrayWet;
        }

        // A coarse texel mixes a river's bed with its banks, which would stand over the water and break a narrow river into pieces. Where enough
        // of the texel is wet, its water shows over its ground.
        static float[] KeepNarrowWater(float[] ArrayLevels, float[] ArrayGround, float[] ArrayWet)
        {
            float[] ArrayKept = new float[ArrayLevels.Length];
            for (int T = 0; T < ArrayKept.Length; T++)
            {
                ArrayKept[T] = ArrayLevels[T];
                if (ArrayWet[T] >= WetEnough)
                {
                    ArrayKept[T] = Math.Max(ArrayKept[T], ArrayGround[T] + NarrowDepth);
                }
            }

            return ArrayKept;
        }

        // The levels of the water, with each surface carried on flat under its shores, as far as the coarser levels of the sheet read. Between a wet
        // sample and a dry one, the water would otherwise climb the bank to the dry sample's own level.
        float[] CreateFlatWater()
        {
            float[] ArrayFlat = new float[ArrayWaterLevel.Length];
            Array.Copy(ArrayWaterLevel, ArrayFlat, ArrayFlat.Length);
            if (!HasWater)
            {
                return ArrayFlat;
            }

            // The surface each reached sample carries on, whatever its own ground lets it show.
            float[] ArraySurface = new float[ArrayWaterLevel.Length];
            bool[] ArrayReached = new bool[ArrayWaterLevel.Length];
            List<int> ListFrontier = new List<int>();
            for (int S = 0; S < ArrayFlat.Length; S++)
            {
                if (ArrayWaterLevel[S] > ArrayHeights[S])
                {
                    ArraySurface[S] = ArrayWaterLevel[S];
                    ArrayReached[S] = true;
                    ListFrontier.Add(S);
                }
            }

            for (int R = 0; R < ShoreReach; R++)
            {
                List<int> ListNext = new List<int>();
                foreach (int Shore in ListFrontier)
                {
                    int Column = Shore % CountX;
                    int Row = Shore / CountX;
                    for (int Z = Math.Max(0, Row - 1); Z <= Math.Min(CountZ - 1, Row + 1); Z++)
                    {
                        for (int X = Math.Max(0, Column - 1); X <= Math.Min(CountX - 1, Column + 1); X++)
                        {
                            int Dry = Z * CountX + X;
                            if (ArrayReached[Dry])
                            {
                                continue;
                            }

                            ArrayReached[Dry] = true;
                            ArraySurface[Dry] = ArraySurface[Shore];
                            // Over a bank that rises out of the water, the surface goes on exactly as it is: the water then ends where the bank crosses
                            // it, between two samples. Any lower, the shore would jump from sample to sample in teeth.
                            if (ArrayHeights[Dry] > ArraySurface[Dry])
                            {
                                ArrayFlat[Dry] = ArraySurface[Dry];
                            }
                            else
                            {
                                ArrayFlat[Dry] = ArrayHeights[Dry] - HorizonSheet.DryDepth;
                            }

                            ListNext.Add(Dry);
                        }
                    }
                }

                ListFrontier = ListNext;
            }

            return ArrayFlat;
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

        void ReleaseTextures()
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

            if (WaterLookTexture != null)
            {
                WaterLookTexture.Dispose();
                WaterLookTexture = null;
            }
        }
    }
}
