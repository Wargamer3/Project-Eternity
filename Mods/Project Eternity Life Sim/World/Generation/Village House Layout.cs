using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A village house whose pieces were modeled together, each one running into its neighbors, so the house has no gap.
    // Each house lists its own pieces and furniture. Sizes are in meters, and the front looks toward -Z.
    public class VillageHouseLayout
    {
        public const string ModelRoot = "Content/Life Sim/Assets/Models/Village Houses";

        private const float Meter = PracticeMath.UnitsPerMeter;
        private const float GroundFloorTop = 0.06f;
        private const float StoryHeight = 3f;
        private const float HearthTop = 0.11f;
        private const float HearthReach = 8f * Meter;
        private const float CandleReach = 4.5f * Meter;
        private const float LampReach = 6f * Meter;
        private const float ChandelierReach = 10f * Meter;
        private const float BedLength = 2.05f;
        private const string BedModel = "Content/Life Sim/Assets/Models/Village Cottages/Cottage Bed.glb";
        private const string LampModel = "Content/Life Sim/Assets/Models/Imported/Demonic Village/Props/Lantern.glb";
        // From the wall of the house to the stones in front of its gate, and the ground along the wall that belongs to the house.
        private const float GardenDepth = 2.75f;
        private const float GardenWallMargin = 0.6f;
        private const float FenceMargin = 0.2f;

        private static readonly BoundingBox BedBounds = new BoundingBox(new Vector3(-0.9666f, 0f, -1.97f), new Vector3(1.0126f, 1.3546f, 1.97f));
        private static readonly BoundingBox LampBounds = new BoundingBox(new Vector3(-0.10239f, -0.01065f, -0.10927f), new Vector3(0.10208f, 0.49396f, 0.10882f));

        // The folder of its models, one for each kind of house.
        public readonly string FolderName;
        // The ground the house needs level.
        public readonly Vector2 PadCenter;
        public readonly Vector2 PadHalf;
        // Where someone stands in front of the door.
        public readonly Vector2 Entrance;
        public readonly float RoofHalfWidth;
        public readonly List<BuildingItem> Buildings;
        public readonly List<FurnitureItem> Furniture;
        // Null for a building right on the street.
        public VillageGarden FrontGarden;
        // Whether every model was found and every furniture had its place.
        public bool Complete;

        private readonly string ModelFolder;

        protected VillageHouseLayout(string FolderName, Vector2 PadCenter, Vector2 PadHalf, Vector2 Entrance, float RoofHalfWidth)
        {
            this.PadCenter = PadCenter;
            this.PadHalf = PadHalf;
            this.Entrance = Entrance;
            this.RoofHalfWidth = RoofHalfWidth;
            this.FolderName = FolderName;
            ModelFolder = ModelRoot + "/" + FolderName + "/";
            Buildings = new List<BuildingItem>();
            Furniture = new List<FurnitureItem>();
            Complete = true;
        }

        // Half the ground the house covers around its middle, its roof included.
        public Vector2 GetHalf()
        {
            return new Vector2(RoofHalfWidth, PadHalf.Y + Math.Abs(PadCenter.Y)) * Meter;
        }

        protected void AddPiece(string Name, BuildingKind Kind, int Floor, float Angle)
        {
            string Model = ModelFolder + Name + ".glb";
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface == null)
            {
                Complete = false;
                return;
            }

            BuildingItem Piece = new BuildingItem();
            Piece.Kind = Kind;
            Piece.Floor = Floor;
            Piece.FitModel(Model, Vector3.Zero, Surface.ModelStart, Surface.ModelStart + Surface.ModelSize, Angle, new Vector3(0.62f, 0.55f, 0.46f));
            Buildings.Add(Piece);
        }

        // The leaf turns around its hinge, which is where its model starts.
        protected void AddFrontDoor(float HingeX, float HingeZ)
        {
            string Model = ModelFolder + "Front Door.glb";
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface == null)
            {
                Complete = false;
                return;
            }

            FurnitureItem Door = new FurnitureItem();
            Door.Kind = BoxKind.DoorLeaf;
            Door.Interaction = CottageLayout.FrontDoorName;
            Door.FitModel(Model, new Vector3(HingeX, GroundFloorTop + 0.01f, HingeZ), Surface.ModelStart, Surface.ModelStart + Surface.ModelSize, 0f, new Vector3(0.45f, 0.35f, 0.26f));
            Furniture.Add(Door);
        }

        // The garden made for this house, from its front wall to the street.
        protected void AddFrontGarden(float HalfWidth, float FrontWall)
        {
            Vector2 Center = new Vector2(0f, FrontWall - (GardenDepth + GardenWallMargin) * 0.5f);
            Vector2 Half = new Vector2(HalfWidth + FenceMargin, (GardenDepth - GardenWallMargin) * 0.5f);
            FrontGarden = new VillageGarden(ModelRoot + "/Front Gardens/" + FolderName + ".glb", Vector2.Zero, Center, Half);
        }

        // A model of this building people work at.
        protected void AddStation(string Name, string Interaction, float X, float Z, float Angle)
        {
            string Model = ModelFolder + Name + ".glb";
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface == null)
            {
                Complete = false;
                return;
            }

            FurnitureItem Station = new FurnitureItem();
            Station.Kind = BoxKind.SmallCube;
            Station.Interaction = Interaction;
            Station.FitModel(Model, new Vector3(X, GroundFloorTop, Z), Surface.ModelStart, Surface.ModelStart + Surface.ModelSize, Angle, new Vector3(0.45f, 0.42f, 0.38f));
            Furniture.Add(Station);
        }

        // A lantern hanging from the beams. Bottom is the height of its foot.
        protected void AddLamp(float X, float Z, float Bottom)
        {
            FurnitureItem Lamp = new FurnitureItem();
            Lamp.Kind = BoxKind.Passable;
            Lamp.Interaction = FurnitureItem.LampName;
            Lamp.FitModel(LampModel, new Vector3(X, Bottom - LampBounds.Min.Y, Z), LampBounds.Min, LampBounds.Max, 0f, new Vector3(0.50f, 0.44f, 0.37f));
            Lamp.LightReach = LampReach;
            Furniture.Add(Lamp);
        }

        // A light modeled with the building, where it hangs from the beams.
        protected void AddChandelier(string Name)
        {
            string Model = ModelFolder + Name + ".glb";
            SurfaceItem Surface = WallCatalog.FittedModel(Model);
            if (Surface == null)
            {
                Complete = false;
                return;
            }

            FurnitureItem Chandelier = new FurnitureItem();
            Chandelier.Kind = BoxKind.Passable;
            Chandelier.Interaction = FurnitureItem.LampName;
            Chandelier.FitModel(Model, Vector3.Zero, Surface.ModelStart, Surface.ModelStart + Surface.ModelSize, 0f, new Vector3(0.50f, 0.44f, 0.37f));
            Chandelier.LightReach = ChandelierReach;
            Furniture.Add(Chandelier);
        }

        // Placed as a player would place it, then set on the boards of its floor when it stands on them.
        protected bool AddFixture(string Name, float X, float Z, float Angle, int Floor)
        {
            Vector3 Spot = new Vector3(X * Meter, Z * Meter, 0f);
            BuildResult Placement = BuildPlan.Commit(Name, Spot, Spot, false, Floor, false, Meter, Furniture, Buildings, Angle);
            if (!Placement.Valid)
            {
                Complete = false;
                return false;
            }

            foreach (FurnitureItem Fixture in Placement.AddFurniture)
            {
                Fixture.Position = new Vector3(Fixture.Position.X, Fixture.Position.Y, Math.Max(Fixture.Position.Z, GetFloorTop(Floor)));
                Furniture.Add(Fixture);
            }

            return true;
        }

        // One candle lights the room it stands in.
        protected void AddCandle(string Name, float X, float Z, int Floor)
        {
            if (AddFixture(Name, X, Z, 0f, Floor))
            {
                Furniture[Furniture.Count - 1].LightReach = CandleReach;
            }
        }

        protected void AddBed(float X, float Z, float Angle, int Floor)
        {
            if (!AddFixture("Single Bed", X, Z, Angle, Floor))
            {
                return;
            }

            FurnitureItem Bed = Furniture[Furniture.Count - 1];
            Bed.FitModel(BedModel, Vector3.Zero, BedBounds.Min, BedBounds.Max, Angle, Bed.Swatch);
            float Scale = BedLength / (BedBounds.Max.Z - BedBounds.Min.Z);
            Bed.Width *= Scale;
            Bed.Height *= Scale;
            Bed.Length *= Scale;
            Bed.Position = new Vector3(X * Meter, Z * Meter, GetFloorTop(Floor));
        }

        // The fire stands inside the masonry, where nothing else could be placed.
        protected void AddHearthFire(float X, float Z, float Angle)
        {
            AddFire(X, Z, Angle, HearthTop);
        }

        // Bottom is the height of the stones it burns on.
        protected void AddFire(float X, float Z, float Angle, float Bottom)
        {
            Vector3 Spot = new Vector3(X * Meter, Z * Meter, 0f);
            BuildResult Placement = BuildPlan.Commit("Hearthvale Campfire", Spot, Spot, false, 0, false, Meter, new List<FurnitureItem>(), new List<BuildingItem>(), Angle);
            if (!Placement.Valid)
            {
                Complete = false;
                return;
            }

            foreach (FurnitureItem Fire in Placement.AddFurniture)
            {
                Fire.Width = 1.02f * Meter;
                Fire.Length = 0.46f * Meter;
                Fire.Height = 0.32f * Meter;
                Fire.LightReach = HearthReach;
                Fire.LightIntensity = 1.5f;
                Fire.Position = new Vector3(Spot.X, Spot.Y, Bottom * Meter);
                Furniture.Add(Fire);
            }
        }

        private static float GetFloorTop(int Floor)
        {
            if (Floor > 0)
            {
                return Floor * StoryHeight * Meter;
            }

            return GroundFloorTop * Meter;
        }
    }
}
