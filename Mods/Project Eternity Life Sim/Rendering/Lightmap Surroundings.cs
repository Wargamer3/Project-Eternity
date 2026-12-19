using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What stands around a structure's lightmap bake and only stops and reflects its paths, in the structure's frame: the ground, the
    // models and plain boxes of the other structures and of the loose pieces, and the trees, within Margin of the structure. Without
    // them, a wall takes sky from below and no sunlight back from the ground. The ground under the structure's floors is left out, as
    // the floors hide it. A dungeon floor has no surroundings.
    public class LightmapSurroundings
    {
        // How far around the structure the bake looks: 16 meters, as far as a ground map looks around its chunk.
        const float Margin = GroundMapScene.Margin;
        // The terrain color atlas holds this many materials.
        const int MaterialCount = 8;

        // Three corners and one linear albedo per blocker: the ground and the plain boxes.
        public readonly List<Vector3> ListBlockerCorner;
        public readonly List<Vector3> ListBlockerAlbedo;
        // The pieces with a model, as model paths and poses, and whether each is a lamp, which lets the lamps' rays through.
        public readonly List<string> ListModelPath;
        public readonly List<Matrix> ListModelWorld;
        public readonly List<bool> ListModelFixture;
        public readonly List<LifeSimForestModel> ListTreeModel;
        public readonly List<Matrix> ListTreeWorld;
        readonly List<Structure> ListNearbyStructure;
        readonly List<BuildingItem> ListNearbyBuilding;
        readonly List<FurnitureItem> ListNearbyFurniture;
        readonly List<PlacedPiece> ListPiece;
        readonly List<Matrix> ListPieceWorld;
        readonly List<bool> ListPieceFixture;
        readonly List<Vector3> ListBoxCorner;
        readonly List<Vector3> ListBoxAlbedo;
        readonly List<BuildingItem> ListFloor;
        readonly Color[] ArrayMaterials;

        // The rectangle the bake looks within, in the structure's frame on the ground.
        float MinX;
        float MinY;
        float MaxX;
        float MaxY;

        public LightmapSurroundings()
        {
            ListBlockerCorner = new List<Vector3>();
            ListBlockerAlbedo = new List<Vector3>();
            ListModelPath = new List<string>();
            ListModelWorld = new List<Matrix>();
            ListModelFixture = new List<bool>();
            ListTreeModel = new List<LifeSimForestModel>();
            ListTreeWorld = new List<Matrix>();
            ListNearbyStructure = new List<Structure>();
            ListNearbyBuilding = new List<BuildingItem>();
            ListNearbyFurniture = new List<FurnitureItem>();
            ListPiece = new List<PlacedPiece>();
            ListPieceWorld = new List<Matrix>();
            ListPieceFixture = new List<bool>();
            ListBoxCorner = new List<Vector3>();
            ListBoxAlbedo = new List<Vector3>();
            ListFloor = new List<BuildingItem>();
            ArrayMaterials = new Color[MaterialCount];
        }

        public void Clear()
        {
            ListBlockerCorner.Clear();
            ListBlockerAlbedo.Clear();
            ListModelPath.Clear();
            ListModelWorld.Clear();
            ListModelFixture.Clear();
            ListTreeModel.Clear();
            ListTreeWorld.Clear();
            ListNearbyStructure.Clear();
            ListFloor.Clear();
        }

        // Gathers what stands around House among the loaded chunks of Maps.
        public void Gather(GraphicsDevice Device, Structure House, IList<MapInfo> Maps)
        {
            Clear();
            BoundingBox Bounds = House.Bounds;
            Vector2 Origin = House.Origin;
            MinX = Bounds.Min.X - Margin - Origin.X;
            MinY = Bounds.Min.Y - Margin - Origin.Y;
            MaxX = Bounds.Max.X + Margin - Origin.X;
            MaxY = Bounds.Max.Y + Margin - Origin.Y;
            foreach (BuildingItem ActiveBuilding in House.Buildings)
            {
                if (ActiveBuilding.Kind == BuildingKind.Floor || ActiveBuilding.Kind == BuildingKind.FlimsyFloor)
                {
                    ListFloor.Add(ActiveBuilding);
                }
            }

            TerrainMaterials.ReadMaterialColors(Device, ArrayMaterials);
            foreach (MapInfo ActiveMap in Maps)
            {
                float ChunkMinX;
                float ChunkMinY;
                float ChunkMaxX;
                float ChunkMaxY;
                if (!StructureWorld.RectOf(ActiveMap, 0f, out ChunkMinX, out ChunkMinY, out ChunkMaxX, out ChunkMaxY))
                {
                    continue;
                }

                if (ChunkMaxX < MinX + Origin.X || ChunkMinX > MaxX + Origin.X || ChunkMaxY < MinY + Origin.Y || ChunkMinY > MaxY + Origin.Y)
                {
                    continue;
                }

                // Added to a point local to the chunk, gives the same point in the structure's frame.
                Vector2 Shift = StructureWorld.OriginOf(ActiveMap) - Origin;
                if (GroundMapScene.HasMappableGround(ActiveMap))
                {
                    AddGround(ActiveMap, Shift);
                }

                ListNearbyBuilding.Clear();
                ListNearbyFurniture.Clear();
                foreach (BuildingItem LooseBuilding in ActiveMap.LooseBuildings)
                {
                    if (IsWithin(LooseBuilding.Body.Position.X + Shift.X, LooseBuilding.Body.Position.Y + Shift.Y))
                    {
                        ListNearbyBuilding.Add(LooseBuilding);
                    }
                }

                foreach (FurnitureItem LooseFurniture in ActiveMap.LooseFurniture)
                {
                    if (LooseFurniture != null && IsWithin(LooseFurniture.Body.Position.X + Shift.X, LooseFurniture.Body.Position.Y + Shift.Y))
                    {
                        ListNearbyFurniture.Add(LooseFurniture);
                    }
                }

                AddPieces(ListNearbyBuilding, ListNearbyFurniture, Shift);
                AddTrees(Device, ActiveMap, Shift);
            }

            House.World.Overlapping(MinX + Origin.X, MinY + Origin.Y, MaxX + Origin.X, MaxY + Origin.Y, ListNearbyStructure);
            foreach (Structure NearbyStructure in ListNearbyStructure)
            {
                if (NearbyStructure != House)
                {
                    AddPieces(NearbyStructure.Buildings, NearbyStructure.Furniture, NearbyStructure.Origin - Origin);
                }
            }

            ListNearbyStructure.Clear();
            ListNearbyBuilding.Clear();
            ListNearbyFurniture.Clear();
            ListFloor.Clear();
        }

        bool IsWithin(float X, float Y)
        {
            return X >= MinX && X <= MaxX && Y >= MinY && Y <= MaxY;
        }

        // The chunk's ground within the rectangle, as GroundMapScene gives it to the blockers of a ground map.
        void AddGround(MapInfo GroundChunk, Vector2 Shift)
        {
            HeightField Field = GroundChunk.Heights;
            Vector3 Corner = ChunkOrigin.Shift(GroundChunk);
            Vector3 GroundShift = new Vector3(Shift.X, 0f, Shift.Y);
            Color[] ArrayAlbedo = new Color[Field.SamplesX * Field.SamplesZ];
            for (int Z = 0; Z < Field.SamplesZ; Z++)
            {
                for (int X = 0; X < Field.SamplesX; X++)
                {
                    ArrayAlbedo[Z * Field.SamplesX + X] = GroundMapScene.GroundAlbedo(Field, X, Z, Corner, ArrayMaterials);
                }
            }

            for (int Z = 0; Z < Field.SamplesZ - 1; Z++)
            {
                for (int X = 0; X < Field.SamplesX - 1; X++)
                {
                    int A = Z * Field.SamplesX + X;
                    int B = A + 1;
                    int C = A + Field.SamplesX;
                    int D = C + 1;
                    Vector3 Low = Field.DrawVertices[A].Position + GroundShift;
                    Vector3 High = Field.DrawVertices[D].Position + GroundShift;
                    if (High.X < MinX || Low.X > MaxX || High.Z < MinY || Low.Z > MaxY || IsUnderFloor((Low.X + High.X) * 0.5f, (Low.Z + High.Z) * 0.5f))
                    {
                        continue;
                    }

                    AddGroundBlocker(Field, ArrayAlbedo, GroundShift, A, C, B);
                    AddGroundBlocker(Field, ArrayAlbedo, GroundShift, B, C, D);
                }
            }
        }

        void AddGroundBlocker(HeightField Field, Color[] ArrayAlbedo, Vector3 GroundShift, int A, int B, int C)
        {
            ListBlockerCorner.Add(Field.DrawVertices[A].Position + GroundShift);
            ListBlockerCorner.Add(Field.DrawVertices[B].Position + GroundShift);
            ListBlockerCorner.Add(Field.DrawVertices[C].Position + GroundShift);
            ListBlockerAlbedo.Add(GroundMapScene.LinearGroundAlbedo(ArrayAlbedo[A], ArrayAlbedo[B], ArrayAlbedo[C]));
        }

        // Whether a point of the ground, in the structure's frame, lies under one of its floors.
        bool IsUnderFloor(float X, float Y)
        {
            foreach (BuildingItem ActiveFloor in ListFloor)
            {
                BoxVolume Box = ActiveFloor.Body;
                Vector2 Offset = new Vector2(X - Box.Position.X, Y - Box.Position.Y);
                float Cos = MathF.Cos(Box.Angle);
                float Sin = MathF.Sin(Box.Angle);
                // Undoes the piece's turn, the inverse of its RotationY(-Angle).
                Vector2 Along = new Vector2(Offset.X * Cos + Offset.Y * Sin, Offset.Y * Cos - Offset.X * Sin);
                if (Math.Abs(Along.X) <= Box.Width * 0.5f && Math.Abs(Along.Y) <= Box.Length * 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        // Shift moves the pieces' frame into the structure's frame on the ground.
        void AddPieces(IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture, Vector2 Shift)
        {
            ListPiece.Clear();
            ListPieceWorld.Clear();
            ListPieceFixture.Clear();
            PlacedBoxDraw.CopyLightmapPieces(Buildings, Furniture, ListPiece, ListPieceWorld, ListPieceFixture);
            Matrix PieceShift = Matrix.CreateTranslation(Shift.X, 0f, Shift.Y);
            for (int P = 0; P < ListPiece.Count; P++)
            {
                ListModelPath.Add(ListPiece[P].Model);
                ListModelWorld.Add(ListPieceWorld[P] * PieceShift);
                ListModelFixture.Add(ListPieceFixture[P]);
            }

            ListBoxCorner.Clear();
            ListBoxAlbedo.Clear();
            PlacedBoxDraw.CopyLightmapBlockers(Buildings, Furniture, ListBoxCorner, ListBoxAlbedo);
            Vector3 BoxShift = new Vector3(Shift.X, 0f, Shift.Y);
            foreach (Vector3 BoxCorner in ListBoxCorner)
            {
                ListBlockerCorner.Add(BoxCorner + BoxShift);
            }

            ListBlockerAlbedo.AddRange(ListBoxAlbedo);
            ListPiece.Clear();
            ListPieceWorld.Clear();
            ListPieceFixture.Clear();
        }

        void AddTrees(GraphicsDevice Device, MapInfo GroundChunk, Vector2 Shift)
        {
            if (GroundChunk.Scatter == null)
            {
                return;
            }

            foreach (ScatterSpot PlantedSpot in GroundChunk.Scatter)
            {
                Matrix World;
                if (!ForestScatter.GlbWorld(PlantedSpot, new Vector3(Shift.X, 0f, Shift.Y), out World))
                {
                    continue;
                }

                Vector3 Foot = World.Translation;
                if (!IsWithin(Foot.X, Foot.Z))
                {
                    continue;
                }

                LifeSimForestModel TreeModel = ForestScatter.TreeModel(Device, PlantedSpot.Model);
                if (TreeModel != null && TreeModel.BakeMesh != null)
                {
                    ListTreeModel.Add(TreeModel);
                    ListTreeWorld.Add(World);
                }
            }
        }
    }
}
