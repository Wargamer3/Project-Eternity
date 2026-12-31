using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The land an open dungeon floor stands on, past the edge of the map: a square one kilometer wide with the floor in its middle. The chunks around people take their ground and their
    // trees from it, and all of it shows in the distance.
    public sealed class OpenLandscape
    {
        // A whole number of forest tiles.
        public const float Size = 1024f * PracticeMath.UnitsPerMeter;
        const int FarSamples = 1025;
        const float FarSpacing = Size / (FarSamples - 1);
        // How far apart the samples of a chunk's ground are, at least, and how many of them a side has at most.
        const float FinestSpacing = 16f;
        const int MostSamples = 257;
        // Trees grow in staggered rows this far apart.
        const float TreeSpacing = 124f;
        const float SteepestTreeSlope = 0.75f;
        // How large the woods and their glades are, in meters, and where on the waves of both they begin.
        const float WoodLength = 105f;
        const float GladeLength = 27f;
        const float WoodStart = 0.06f;
        const float WoodFringe = 0.16f;
        // No tree stands this near to the banks, in meters: the far ground draws them too coarsely, and roots would show out of the rock.
        const float BareEdge = 4.5f;
        // In meters: the height the pines begin at and the one nothing grows at any more. The palms give way to the other trees over this many.
        const float PalmFringe = 4f;
        // Out of the places where a tree of the woods would grow, how many have a palm: they need more light.
        const float PalmShare = 0.34f;
        const float PineStart = 24f;
        const float TreeLine = 56f;
        // Nor this near to the rim of an island in the open sky, in meters.
        const float RimGap = 1.8f;
        // How far under the islands the clouds lie, in meters.
        const float CloudTopDepth = 105f;
        const float CloudBottomDepth = 165f;
        // A hash of the islands' own.
        const int SiteShift = 4801;
        // No tree stands this many cells from a trail or from the walls of a place, nor closer.
        const int TreeGap = 2;
        // Swimmers meet a current this far before the sides of the floor, in meters. It gets stronger the further they go, and brings them back.
        const float CurrentEdge = 3f;
        const float CurrentReach = 3f;

        public readonly FloorLand Ground;
        // The same ground for a floor made of islands. Null for the others.
        public readonly SkyLand Sky;
        // The land people see past the floor, or far under it.
        public readonly FarGround FarGround;
        // Null for a floor that stands on the land.
        public readonly IslandDraw Islands;
        // Between the islands and the land under them. Null for a floor that stands on the land.
        public readonly CloudSea Clouds;
        public readonly LandLook Look;
        // Its first corner in the world, and the first corner of the floor.
        readonly Vector2 Corner;
        readonly Vector2 FloorOrigin;
        readonly float ChunkSize;
        readonly DungeonFloor Floor;
        readonly LandShape Shape;
        // The trees of each chunk, in the coordinates of the chunk.
        readonly Dictionary<Point, List<ScatterSpot>> DicTreeByChunk;

        public OpenLandscape(DungeonFloor Floor, LandShape Shape, Vector2 Corner, float ChunkSize)
        {
            this.Floor = Floor;
            this.Shape = Shape;
            this.Corner = Corner;
            this.ChunkSize = ChunkSize;
            FloorOrigin = GetFloorOrigin(Floor, Corner);
            DicTreeByChunk = new Dictionary<Point, List<ScatterSpot>>();
            FarGround = new FarGround();
            if (Shape.HasIslands)
            {
                Sky = new SkyLand(Floor, Shape);
                Ground = Sky;
                Look = new LandLook(Floor, Ground, FloorOrigin);
                CreateFarGround(new WorldBelow(Floor, Corner - FloorOrigin, Corner + new Vector2(Size) - FloorOrigin));
                Islands = CreateIslands();
                Clouds = new CloudSea((Shape.Level - CloudTopDepth) * PracticeMath.UnitsPerMeter, (Shape.Level - CloudBottomDepth) * PracticeMath.UnitsPerMeter);
                PlantIslandTrees();
            }
            else
            {
                Ground = new OpenLand(Floor, Shape, Corner - FloorOrigin, Corner + new Vector2(Size) - FloorOrigin);
                Look = new LandLook(Floor, Ground, FloorOrigin);
                PlantTrees(CreateFarGround(Ground));
            }
        }

        // The floor in the middle of the land.
        public static Vector2 GetFloorOrigin(DungeonFloor Floor, Vector2 Corner)
        {
            return Corner + (new Vector2(Size) - new Vector2(Floor.Width, Floor.Height) * DungeonKit.CellSize) * 0.5f;
        }

        public bool IsNear(Vector2 WorldMin, Vector2 WorldMax)
        {
            return WorldMax.X >= Corner.X && WorldMax.Y >= Corner.Y && WorldMin.X <= Corner.X + Size && WorldMin.Y <= Corner.Y + Size;
        }

        private float GetSpacing()
        {
            return MathF.Max(FinestSpacing, ChunkSize / (MostSamples - 1));
        }

        // The height of the ground at a point of the world as a chunk holds it: flat triangles between samples, the same ones as HeightField.Sample. For a point no loaded chunk holds.
        public float GetChunkHeight(Vector2 WorldPoint)
        {
            float Spacing = GetSpacing();
            Vector2 SquareCorner = new Vector2(MathF.Floor(WorldPoint.X / Spacing), MathF.Floor(WorldPoint.Y / Spacing)) * Spacing;
            Vector2 Share = (WorldPoint - SquareCorner) / Spacing;
            Vector2 FloorCorner = SquareCorner - FloorOrigin;
            float RightHeight = Ground.GetHeight(FloorCorner.X + Spacing, FloorCorner.Y);
            float LowerHeight = Ground.GetHeight(FloorCorner.X, FloorCorner.Y + Spacing);
            if (Share.X + Share.Y <= 1f)
            {
                float CornerHeight = Ground.GetHeight(FloorCorner.X, FloorCorner.Y);
                return CornerHeight + (RightHeight - CornerHeight) * Share.X + (LowerHeight - CornerHeight) * Share.Y;
            }

            float OppositeHeight = Ground.GetHeight(FloorCorner.X + Spacing, FloorCorner.Y + Spacing);
            return OppositeHeight + (LowerHeight - OppositeHeight) * (1f - Share.X) + (RightHeight - OppositeHeight) * (1f - Share.Y);
        }

        // The chunk's own share of the land.
        public void LayGround(MapInfo Info)
        {
            float Spacing = GetSpacing();
            HeightField Field = new HeightField();
            Field.SamplesX = Convert.ToInt32(ChunkSize / Spacing) + 1;
            Field.SamplesZ = Field.SamplesX;
            Field.Spacing = Spacing;
            Field.Heights = new float[Field.SamplesX * Field.SamplesZ];
            Field.Blends = new Vector4[Field.Heights.Length];
            Field.Land = Shape;
            Vector2 ChunkCorner = new Vector2(Info.ChunkX, Info.ChunkZ) * ChunkSize - FloorOrigin;
            // One more sample on each side, for the slopes of the chunk's edges.
            int Around = Field.SamplesX + 2;
            float[] ArrayHeight = new float[Around * Around];
            Parallel.For(0, Around, delegate (int Row)
            {
                for (int C = 0; C < Around; C++)
                {
                    ArrayHeight[Row * Around + C] = Ground.GetHeight(ChunkCorner.X + (C - 1) * Spacing, ChunkCorner.Y + (Row - 1) * Spacing);
                }
            });
            Parallel.For(0, Field.SamplesZ, delegate (int Row)
            {
                for (int C = 0; C < Field.SamplesX; C++)
                {
                    int Middle = (Row + 1) * Around + C + 1;
                    int Sample = Field.Index(C, Row);
                    float Slope = new Vector2(ArrayHeight[Middle + 1] - ArrayHeight[Middle - 1], ArrayHeight[Middle + Around] - ArrayHeight[Middle - Around]).Length() / (Spacing * 2f);
                    Field.Heights[Sample] = ArrayHeight[Middle];
                    Field.Blends[Sample] = Ground.GetPaint(ChunkCorner.X + C * Spacing, ChunkCorner.Y + Row * Spacing, ArrayHeight[Middle], Slope);
                }
            });

            Field.ArrayCover = GetCovers(Field, ChunkCorner);
            Field.Rebuild();
            Info.Heights = Field;
            Info.Landscape = this;
            Info.Forest = new ForestRecipe();
            Info.Forest.SetName = "CommonTree";
            Info.Forest.Density = 1f;
            Info.Forest.MaxSlope = SteepestTreeSlope;
        }

        // Null where there is ground on the whole chunk.
        HeightField.Covers[] GetCovers(HeightField Field, Vector2 ChunkCorner)
        {
            if (!Shape.HasIslands)
            {
                return null;
            }

            int Columns = Field.SamplesX - 1;
            HeightField.Covers[] ArrayCover = new HeightField.Covers[Columns * (Field.SamplesZ - 1)];
            Parallel.For(0, ArrayCover.Length, delegate (int Square)
            {
                Vector2 Middle = ChunkCorner + new Vector2(Square % Columns + 0.5f, Square / Columns + 0.5f) * Field.Spacing;
                ArrayCover[Square] = Ground.GetCover(Middle.X, Middle.Y, Field.Spacing);
            });
            foreach (HeightField.Covers Cover in ArrayCover)
            {
                if (Cover != HeightField.Covers.Soil)
                {
                    return ArrayCover;
                }
            }

            return null;
        }

        // How far up its shores the sand goes, for what is drawn with the land in view.
        public float GetShoreScale()
        {
            return Shape.ShoreScale;
        }

        // Where the sea carries a swimmer at the point of the world, in units each second.
        public Vector2 GetCurrent(Vector2 WorldPoint)
        {
            Vector2 Edge = new Vector2(CurrentEdge * PracticeMath.UnitsPerMeter);
            Vector2 FloorPoint = WorldPoint - FloorOrigin;
            Vector2 Back = Vector2.Clamp(FloorPoint, Edge, new Vector2(Floor.Width, Floor.Height) * DungeonKit.CellSize - Edge) - FloorPoint;
            float Strength = Back.Length() / (CurrentReach * PracticeMath.UnitsPerMeter);
            return Back / CurrentReach * Strength;
        }

        public List<ScatterSpot> GetTrees(MapInfo Info)
        {
            if (DicTreeByChunk.TryGetValue(new Point(Info.ChunkX, Info.ChunkZ), out List<ScatterSpot> ListTree))
            {
                return new List<ScatterSpot>(ListTree);
            }

            return new List<ScatterSpot>();
        }

        // The horizon draws its trees from the forest canopy, like those of the map.
        public void Show()
        {
            foreach (KeyValuePair<Point, List<ScatterSpot>> ChunkTrees in DicTreeByChunk)
            {
                ForestCanopy.AddTrees(new Vector2(ChunkTrees.Key.X, ChunkTrees.Key.Y) * ChunkSize, ChunkTrees.Value);
            }
        }

        public void Release()
        {
            FarGround.Release();
            if (Islands != null)
            {
                Islands.Release();
                Clouds.Release();
            }

            Look.Release();
            ForestCanopy.RemoveTiles(Corner, Corner + new Vector2(Size));
        }

        float[] CreateFarGround(LandSurface Land)
        {
            float[] ArrayHeight = new float[FarSamples * FarSamples];
            Color[] ArrayPaint = new Color[ArrayHeight.Length];
            float[] ArrayWater = new float[ArrayHeight.Length];
            Vector2 FirstPoint = Corner - FloorOrigin;
            Parallel.For(0, FarSamples, delegate (int Row)
            {
                for (int C = 0; C < FarSamples; C++)
                {
                    int Sample = Row * FarSamples + C;
                    ArrayHeight[Sample] = Land.GetHeight(FirstPoint.X + C * FarSpacing, FirstPoint.Y + Row * FarSpacing);
                    ArrayWater[Sample] = ArrayHeight[Sample] - HorizonSheet.DryDepth;
                }
            });
            Parallel.For(0, FarSamples, delegate (int Row)
            {
                for (int C = 0; C < FarSamples; C++)
                {
                    int Sample = Row * FarSamples + C;
                    ArrayPaint[Sample] = new Color(Land.GetPaint(FirstPoint.X + C * FarSpacing, FirstPoint.Y + Row * FarSpacing, ArrayHeight[Sample], GetFarSlope(ArrayHeight, C, Row)));
                }
            });
            FarGround.Hold(FarSamples, FarSamples, Corner.X, Corner.Y, FarSpacing, FarSpacing, ArrayHeight, ArrayPaint, ArrayWater);
            return ArrayHeight;
        }

        // The rock of each island, and the ground of all of them past the loaded chunks, as fine as theirs.
        IslandDraw CreateIslands()
        {
            int Samples = Convert.ToInt32(Floor.Width * DungeonKit.CellSize / FinestSpacing) + 1;
            float[] ArrayHeight = new float[Samples * Samples];
            Color[] ArrayPaint = new Color[ArrayHeight.Length];
            float[] ArrayWater = new float[ArrayHeight.Length];
            Parallel.For(0, Samples, delegate (int Row)
            {
                for (int C = 0; C < Samples; C++)
                {
                    int Sample = Row * Samples + C;
                    Vector2 FloorPoint = new Vector2(C, Row) * FinestSpacing;
                    ArrayHeight[Sample] = Sky.GetHeight(FloorPoint.X, FloorPoint.Y);
                    ArrayWater[Sample] = ArrayHeight[Sample] - HorizonSheet.DryDepth;
                    if (Sky.GetInside(FloorPoint.X, FloorPoint.Y) >= SkyLand.DrawnInside)
                    {
                        ArrayPaint[Sample] = new Color(Sky.GetPaint(FloorPoint.X, FloorPoint.Y, ArrayHeight[Sample], 0f));
                    }
                }
            });
            FarGround Tops = FarGround.CreateWithGaps();
            Tops.Hold(Samples, Samples, FloorOrigin.X, FloorOrigin.Y, FinestSpacing, FinestSpacing, ArrayHeight, ArrayPaint, ArrayWater);
            List<IslandRock> ListRock = new List<IslandRock>();
            for (int I = 0; I < Sky.Chain.ListIsland.Count; I++)
            {
                ListRock.Add(new IslandRock(Sky, Sky.Chain.ListIsland[I], Floor.VisualHash(I, SiteShift)));
            }

            return new IslandDraw(ListRock, Tops, FloorOrigin);
        }

        // Here and there on the islands, away from their rims, from the trails and from the places.
        void PlantIslandTrees()
        {
            const int Rolls = 1000;
            int SiteCount = Convert.ToInt32(Floor.Width * DungeonKit.CellSize / TreeSpacing);
            for (int R = 0; R < SiteCount; R++)
            {
                for (int S = 0; S < SiteCount; S++)
                {
                    int Hash = Floor.VisualHash(S + SiteShift, R);
                    Vector2 FloorPoint = new Vector2(S + (R % 2) * 0.5f + 0.1f + Hash % 80 * 0.01f, R + 0.1f + Hash / 80 % 80 * 0.01f) * TreeSpacing;
                    FloorPoint = new Vector2(MathF.Floor(FloorPoint.X), MathF.Floor(FloorPoint.Y));
                    if (Sky.GetInside(FloorPoint.X, FloorPoint.Y) >= RimGap && Hash / 6400 % Rolls < GetTreeShare(FloorPoint) * Rolls)
                    {
                        PlantTree(FloorPoint + FloorOrigin, FloorPoint, Hash, ForestScatter.TreeStands.Mixed);
                    }
                }
            }
        }

        static float GetFarSlope(float[] ArrayHeight, int Column, int Row)
        {
            int Left = Math.Max(0, Column - 1);
            int Right = Math.Min(FarSamples - 1, Column + 1);
            int Up = Math.Max(0, Row - 1);
            int Down = Math.Min(FarSamples - 1, Row + 1);
            float Across = (ArrayHeight[Row * FarSamples + Right] - ArrayHeight[Row * FarSamples + Left]) / (Right - Left);
            float Along = (ArrayHeight[Down * FarSamples + Column] - ArrayHeight[Up * FarSamples + Column]) / (Down - Up);
            return MathF.Sqrt(Across * Across + Along * Along) / FarSpacing;
        }

        void PlantTrees(float[] ArrayHeight)
        {
            const int Rolls = 1000;
            int SiteCount = Convert.ToInt32(Size / TreeSpacing) - 1;
            for (int R = 0; R < SiteCount; R++)
            {
                for (int S = 0; S < SiteCount; S++)
                {
                    int Hash = Floor.VisualHash(S + SiteCount, R);
                    Vector2 Site = new Vector2(S + (R % 2) * 0.5f + 0.1f + Hash % 80 * 0.01f, R + 0.1f + Hash / 80 % 80 * 0.01f) * TreeSpacing;
                    // Whole units: the same sums in the chunk and in the canopy give the same place.
                    Site = new Vector2(MathF.Floor(Site.X), MathF.Floor(Site.Y));
                    int Column = Convert.ToInt32(Site.X / FarSpacing);
                    int Row = Convert.ToInt32(Site.Y / FarSpacing);
                    float Elevation = ArrayHeight[Row * FarSamples + Column] / PracticeMath.UnitsPerMeter;
                    if (Elevation < Shape.LowestTree || Elevation > TreeLine || GetFarSlope(ArrayHeight, Column, Row) > SteepestTreeSlope)
                    {
                        continue;
                    }

                    Vector2 FloorPoint = Site + Corner - FloorOrigin;
                    ForestScatter.TreeStands Stand = GetStand(Elevation, Hash);
                    float TreeShare = GetTreeShare(FloorPoint);
                    if (Stand == ForestScatter.TreeStands.Palm && Ground.GetEdge(FloorPoint.X, FloorPoint.Y) > 0f)
                    {
                        TreeShare *= PalmShare;
                    }

                    if (Hash / 6400 % Rolls < TreeShare * Rolls)
                    {
                        PlantTree(Site + Corner, FloorPoint, Hash, Stand);
                    }
                }
            }
        }

        // Palms by the sea, pines on the mountains, and the trees of the lowlands between them.
        ForestScatter.TreeStands GetStand(float Elevation, int Hash)
        {
            const int Rolls = 100;
            if (Elevation > PineStart + Hash % 9)
            {
                return ForestScatter.TreeStands.Pine;
            }

            if (Shape.PalmEnd > 0f && Hash / 7 % Rolls < (Shape.PalmEnd - Elevation) / PalmFringe * Rolls)
            {
                return ForestScatter.TreeStands.Palm;
            }

            return ForestScatter.TreeStands.Mixed;
        }

        void PlantTree(Vector2 WorldPoint, Vector2 FloorPoint, int Hash, ForestScatter.TreeStands Stand)
        {
            // Its roots are a little under the ground, which the far view draws less finely.
            const float RootDepth = 3f;
            Point ChunkPlace = new Point(Convert.ToInt32(MathF.Floor(WorldPoint.X / ChunkSize)), Convert.ToInt32(MathF.Floor(WorldPoint.Y / ChunkSize)));
            if (!DicTreeByChunk.TryGetValue(ChunkPlace, out List<ScatterSpot> ListTree))
            {
                ListTree = new List<ScatterSpot>();
                DicTreeByChunk.Add(ChunkPlace, ListTree);
            }

            Vector2 LocalPoint = WorldPoint - ChunkPlace.ToVector2() * ChunkSize;
            ListTree.Add(ForestScatter.CreateWildTree(new Vector3(LocalPoint, Ground.GetHeight(FloorPoint.X, FloorPoint.Y) - RootDepth), Hash, Stand));
        }

        // Woods past the banks, with wide openings between them that show the mountains, and a few trees by themselves elsewhere.
        float GetTreeShare(Vector2 FloorPoint)
        {
            float Edge = Ground.GetEdge(FloorPoint.X, FloorPoint.Y);
            Vector2 Place = FloorPoint / PracticeMath.UnitsPerMeter;
            float Woods = LandNoise.Get(Place.X / WoodLength + 11f, Place.Y / WoodLength) * 0.8f + LandNoise.Get(Place.X / GladeLength, Place.Y / GladeLength) * 0.3f;
            Woods = MathHelper.Clamp((Woods - WoodStart) / WoodFringe, 0f, 1f);
            if (Edge > 0f)
            {
                return MathHelper.Clamp((Edge - BareEdge) / 6f, 0f, 1f) * MathHelper.Lerp(Shape.LoneTreeShare, Shape.WoodShare, Woods);
            }

            // The ground in the middle of a cell next to the edge is still open.
            Point TreeCell = new Point(Convert.ToInt32(MathF.Floor(FloorPoint.X / DungeonKit.CellSize)), Convert.ToInt32(MathF.Floor(FloorPoint.Y / DungeonKit.CellSize)));
            if (IsNearPeople(TreeCell))
            {
                return 0f;
            }

            return Shape.LoneTreeShare * (0.4f + Woods);
        }

        bool IsNearPeople(Point TreeCell)
        {
            for (int Y = TreeCell.Y - TreeGap; Y <= TreeCell.Y + TreeGap; Y++)
            {
                for (int X = TreeCell.X - TreeGap; X <= TreeCell.X + TreeGap; X++)
                {
                    DungeonCell NearCell = Floor.At(X, Y);
                    if (NearCell != null && (NearCell.RoomId >= 0 || NearCell.Reserved))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
