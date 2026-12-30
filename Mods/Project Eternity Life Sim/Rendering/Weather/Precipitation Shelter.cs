using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What keeps the snow and rain off the places around the eye, over a window that follows it.
    // The roof map is the depth of the pieces seen straight from above, drawn from their real models on the GPU, so the rain stops on
    // the slopes of the roofs. It only draws the models the scene has loaded, and the boxes of the others until they load. It is drawn
    // again, and read back for the drops simulated on the CPU, only when the window moves, a piece in it changes or a model loads. Nothing is drawn
    // while neither rain nor snow falls in view.
    // The crown map holds, per cell, the bottom and top of the thickest tree crown and the share of the rain the crowns let through.
    public static class PrecipitationShelter
    {
        const int Cells = 64;
        const float CellSize = 32f;
        // How far the eye may move from the window's centre, in cells, before the window follows it.
        const int Slack = 8;
        // How far past the window a trunk may stand and still spread its crown into it.
        const float CrownReach = 400f;
        // Texels of the roof map across the window, a quarter of a meter each.
        const int RoofTexels = 256;
        // The roof map's depth where nothing stands, as it is cleared.
        const float EmptyDepth = 0.99999f;
        // Room left above the highest piece and below the lowest one in the roof map's depth range.
        const float RoofMargin = 64f;
        // How long the map waits before it takes what loaded or changed in the window. Reading it back waits for the GPU, too long for each model of a town.
        const double SecondsBetweenChanges = 1d;

        static readonly Vector4[] ArrayCrowns;
        // The leaf cover of the thickest crown found over each cell while the crowns are laid down.
        static readonly float[] ArrayThickest;
        static readonly float[] ArrayRoofDepth;
        static readonly List<MapInfo> ListWindowChunks;
        static readonly List<StructureWorld> ListWorlds;
        static readonly List<Structure> ListRoofStructures;
        static readonly Stopwatch SinceDrawn;
        static Texture2D CrownMap;
        static RenderTarget2D RoofMap;
        static Point FirstCell;
        static int DrawnSignature;
        static bool Mapped;
        // The height of depth 0 in the roof map, and the height the depth range spans below it.
        static float RoofTop;
        static float RoofRange;

        public static Vector2 Origin
        {
            get
            {
                return new Vector2(FirstCell.X * CellSize, FirstCell.Y * CellSize);
            }
        }

        public static float Span
        {
            get
            {
                return Cells * CellSize;
            }
        }

        public static bool Ready
        {
            get
            {
                return Mapped && CrownMap != null && !CrownMap.IsDisposed;
            }
        }

        public static Texture2D Crowns
        {
            get
            {
                return CrownMap;
            }
        }

        public static Texture2D Roofs
        {
            get
            {
                return RoofMap;
            }
        }

        public static float RoofMapTop
        {
            get
            {
                return RoofTop;
            }
        }

        public static float RoofMapRange
        {
            get
            {
                return RoofRange;
            }
        }

        static PrecipitationShelter()
        {
            ArrayCrowns = new Vector4[Cells * Cells];
            ArrayThickest = new float[Cells * Cells];
            ArrayRoofDepth = new float[RoofTexels * RoofTexels];
            ListWindowChunks = new List<MapInfo>();
            ListWorlds = new List<StructureWorld>();
            ListRoofStructures = new List<Structure>();
            SinceDrawn = new Stopwatch();
        }

        // Runs before the scene, with the other passes that draw away from it, because drawing the roof map changes the render target.
        public static void Prepare(GraphicsDevice Device, Vector3 Eye)
        {
            Point EyeCell = new Point(Convert.ToInt32(Math.Floor(Eye.X / CellSize)), Convert.ToInt32(Math.Floor(Eye.Z / CellSize)));
            bool Moved = false;
            if (CrownMap == null || CrownMap.IsDisposed || CrownMap.GraphicsDevice != Device)
            {
                CrownMap = new Texture2D(Device, Cells, Cells, false, SurfaceFormat.Vector4);
                RoofMap = new RenderTarget2D(Device, RoofTexels, RoofTexels, false, SurfaceFormat.Single, DepthFormat.Depth24);
                FirstCell = new Point(EyeCell.X - Cells / 2, EyeCell.Y - Cells / 2);
                Moved = true;
            }

            Point Centre = new Point(FirstCell.X + Cells / 2, FirstCell.Y + Cells / 2);
            if (Math.Abs(EyeCell.X - Centre.X) > Slack || Math.Abs(EyeCell.Y - Centre.Y) > Slack)
            {
                FirstCell = new Point(EyeCell.X - Cells / 2, EyeCell.Y - Cells / 2);
                Moved = true;
            }

            if (!Moved && SinceDrawn.Elapsed.TotalSeconds < SecondsBetweenChanges)
            {
                return;
            }

            GatherWindow();
            // The models the scene loads replace their boxes in the roof map.
            int Signature = WindowSignature() * 31 + LifeSimRenderResources.Get(Device).PlacedModelLoads;
            if (!Moved && Signature == DrawnSignature)
            {
                return;
            }

            DrawnSignature = Signature;
            SinceDrawn.Restart();
            LayCrowns();
            CrownMap.SetData(ArrayCrowns);
            DrawRoofs(Device);
        }

        // The height where the rain falling on the place stops, or WeatherDraw.NoCover over open ground. False when the place lies
        // outside the roof map.
        public static bool GetRoofTop(float WorldX, float WorldZ, out float Top)
        {
            Top = WeatherDraw.NoCover;
            if (!Mapped)
            {
                return false;
            }

            Vector2 WindowOrigin = Origin;
            int Column = Convert.ToInt32(Math.Floor((WorldX - WindowOrigin.X) / Span * RoofTexels));
            int Row = Convert.ToInt32(Math.Floor((WorldZ - WindowOrigin.Y) / Span * RoofTexels));
            if (Column < 0 || Row < 0 || Column >= RoofTexels || Row >= RoofTexels)
            {
                return false;
            }

            float Depth = ArrayRoofDepth[Row * RoofTexels + Column];
            if (Depth < EmptyDepth)
            {
                Top = RoofTop - Depth * RoofRange;
            }

            return true;
        }

        // The chunks the window and the crowns around it reach, and the structures standing in the window.
        static void GatherWindow()
        {
            ListWindowChunks.Clear();
            ListWorlds.Clear();
            ListRoofStructures.Clear();
            List<MapInfo> ListMaps = ChunkCross.Maps;
            if (ListMaps == null)
            {
                return;
            }

            Vector2 WindowOrigin = Origin;
            foreach (MapInfo Chunk in ListMaps)
            {
                if (Chunk == null || Chunk.MapMapContainer == null)
                {
                    continue;
                }

                float OffsetX = Chunk.MapMapContainer.OffsetX;
                float OffsetY = Chunk.MapMapContainer.OffsetY;
                if (OffsetX + Chunk.MapMapContainer.SpanX < WindowOrigin.X - CrownReach || OffsetX > WindowOrigin.X + Span + CrownReach
                    || OffsetY + Chunk.MapMapContainer.SpanY < WindowOrigin.Y - CrownReach || OffsetY > WindowOrigin.Y + Span + CrownReach)
                {
                    continue;
                }

                ListWindowChunks.Add(Chunk);
                if (Chunk.Structures != null && !ListWorlds.Contains(Chunk.Structures))
                {
                    ListWorlds.Add(Chunk.Structures);
                }
            }

            foreach (StructureWorld ActiveWorld in ListWorlds)
            {
                ActiveWorld.Overlapping(WindowOrigin.X, WindowOrigin.Y, WindowOrigin.X + Span, WindowOrigin.Y + Span, ListRoofStructures);
            }
        }

        // Changes when a chunk comes or goes, its trees or loose pieces change, or a structure in the window is edited or loads.
        static int WindowSignature()
        {
            int Signature = 17;
            foreach (MapInfo Chunk in ListWindowChunks)
            {
                Signature = Signature * 31 + RuntimeHelpers.GetHashCode(Chunk);
                if (Chunk.Scatter != null)
                {
                    Signature = Signature * 31 + RuntimeHelpers.GetHashCode(Chunk.Scatter) + Chunk.Scatter.Count;
                }

                if (Chunk.LooseBuildings != null)
                {
                    Signature = Signature * 31 + Chunk.LooseBuildings.Count;
                }

                if (Chunk.LooseFurniture != null)
                {
                    Signature = Signature * 31 + Chunk.LooseFurniture.Count;
                }
            }

            foreach (Structure House in ListRoofStructures)
            {
                Signature = Signature * 31 + RuntimeHelpers.GetHashCode(House);
                Signature = Signature * 31 + House.Revision;
                if (House.PiecesLoaded)
                {
                    Signature = Signature * 31 + 1;
                }
            }

            return Signature;
        }

        // Draws the depth of every piece in the window seen from above, then reads it back for the drops simulated on the CPU.
        static void DrawRoofs(GraphicsDevice Device)
        {
            Vector2 WindowOrigin = Origin;
            float Highest = float.MinValue;
            float Lowest = float.MaxValue;
            foreach (Structure House in ListRoofStructures)
            {
                if (House.Alive && House.PiecesLoaded && House.Count > 0)
                {
                    BoundingBox Bounds = House.Bounds;
                    Highest = Math.Max(Highest, Bounds.Max.Z);
                    Lowest = Math.Min(Lowest, Bounds.Min.Z);
                }
            }

            foreach (MapInfo Chunk in ListWindowChunks)
            {
                if (Chunk.LooseBuildings == null)
                {
                    continue;
                }

                foreach (BuildingItem LoosePiece in Chunk.LooseBuildings)
                {
                    Highest = Math.Max(Highest, LoosePiece.Position.Z + LoosePiece.Height);
                    Lowest = Math.Min(Lowest, LoosePiece.Position.Z);
                }
            }

            RoofTop = Highest + RoofMargin;
            RoofRange = Math.Max(Highest - Lowest, 0f) + RoofMargin * 2f;
            Effect Depth = LifeSimRenderResources.Get(Device).Shadows.GetDepthEffect(Device);
            RenderTargetBinding[] ArrayPrevious = Device.GetRenderTargets();
            Viewport PreviousViewport = Device.Viewport;
            Device.SetRenderTarget(RoofMap);
            Device.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, Vector4.One, 1f, 0);
            if (Depth != null && Highest >= Lowest)
            {
                Device.BlendState = BlendState.Opaque;
                Device.DepthStencilState = DepthStencilState.Default;
                Device.RasterizerState = RasterizerState.CullNone;
                // Looks straight down with the window's X to the right and its Z down the map, as the particles read it.
                Vector3 Above = new Vector3(Span * 0.5f, RoofTop, Span * 0.5f);
                Matrix Look = Matrix.CreateLookAt(Above, Above - Vector3.Up, Vector3.Forward);
                Matrix Projection = Matrix.CreateOrthographic(Span, Span, 0f, RoofRange);
                foreach (Structure House in ListRoofStructures)
                {
                    if (!House.Alive || !House.PiecesLoaded)
                    {
                        continue;
                    }

                    Matrix View = Matrix.CreateTranslation(Convert.ToSingle(House.OriginX - WindowOrigin.X), 0f, Convert.ToSingle(House.OriginY - WindowOrigin.Y)) * Look;
                    PlacedBoxDraw.PiecesDepth(Device, Depth, House.Buildings, House.Furniture, View, Projection, true);
                }

                foreach (MapInfo Chunk in ListWindowChunks)
                {
                    if (Chunk.LooseBuildings == null || Chunk.LooseFurniture == null)
                    {
                        continue;
                    }

                    Matrix View = Matrix.CreateTranslation(Chunk.MapMapContainer.OffsetX - WindowOrigin.X, 0f, Chunk.MapMapContainer.OffsetY - WindowOrigin.Y) * Look;
                    PlacedBoxDraw.PiecesDepth(Device, Depth, Chunk.LooseBuildings, Chunk.LooseFurniture, View, Projection, true);
                }
            }

            Device.SetRenderTargets(ArrayPrevious);
            Device.Viewport = PreviousViewport;
            RoofMap.GetData(ArrayRoofDepth);
            Mapped = true;
        }

        // Lays every crown that reaches the window over the cells it covers, the way ForestScatter.Shade combines them.
        static void LayCrowns()
        {
            for (int C = 0; C < ArrayCrowns.Length; C++)
            {
                ArrayCrowns[C] = new Vector4(ForestScatter.NoCrown, ForestScatter.NoCrown, 1f, 0f);
                ArrayThickest[C] = 0f;
            }

            Vector2 WindowOrigin = Origin;
            foreach (MapInfo Chunk in ListWindowChunks)
            {
                if (Chunk.Scatter == null)
                {
                    continue;
                }

                float OffsetX = Chunk.MapMapContainer.OffsetX;
                float OffsetY = Chunk.MapMapContainer.OffsetY;
                foreach (ScatterSpot Spot in Chunk.Scatter)
                {
                    float Radius = ForestScatter.CrownRadius(Spot);
                    if (Radius <= 0f)
                    {
                        continue;
                    }

                    float TrunkX = Spot.Position.X + OffsetX;
                    float TrunkZ = Spot.Position.Y + OffsetY;
                    int FirstX = Math.Max(Convert.ToInt32(Math.Floor((TrunkX - Radius - WindowOrigin.X) / CellSize)), 0);
                    int LastX = Math.Min(Convert.ToInt32(Math.Floor((TrunkX + Radius - WindowOrigin.X) / CellSize)), Cells - 1);
                    int FirstZ = Math.Max(Convert.ToInt32(Math.Floor((TrunkZ - Radius - WindowOrigin.Y) / CellSize)), 0);
                    int LastZ = Math.Min(Convert.ToInt32(Math.Floor((TrunkZ + Radius - WindowOrigin.Y) / CellSize)), Cells - 1);
                    for (int Z = FirstZ; Z <= LastZ; Z++)
                    {
                        for (int X = FirstX; X <= LastX; X++)
                        {
                            float CellX = WindowOrigin.X + (X + 0.5f) * CellSize;
                            float CellZ = WindowOrigin.Y + (Z + 0.5f) * CellSize;
                            float Leaf = ForestScatter.LeafCover(Spot, TrunkX - CellX, TrunkZ - CellZ);
                            if (Leaf <= 0f)
                            {
                                continue;
                            }

                            int Texel = Z * Cells + X;
                            ArrayCrowns[Texel].Z = Math.Max(ArrayCrowns[Texel].Z * (1f - Leaf), ForestScatter.DeepestShade);
                            if (Leaf > ArrayThickest[Texel])
                            {
                                ArrayThickest[Texel] = Leaf;
                                ArrayCrowns[Texel].X = ForestScatter.CrownBottom(Spot);
                                ArrayCrowns[Texel].Y = Spot.Position.Z + Spot.Height;
                            }
                        }
                    }
                }
            }
        }
    }
}
