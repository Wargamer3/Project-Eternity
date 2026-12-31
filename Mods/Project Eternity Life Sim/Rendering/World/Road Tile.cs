using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal static class RoadTile
    {
        internal const string DirtModel = "Content/Life Sim/Assets/Models/Roads/Dirt Road.glb";
        // A dirt road with two ruts. It has a model of its own so that it can be told apart from the others.
        public const string CartTrackModel = "Content/Life Sim/Assets/Models/Roads/Cart Track.glb";
        const string TavernDirtModel = "Content/Life Sim/Assets/Models/Roads/Tavern Dirt Road.glb";
        const string DemonicModel = "Content/Life Sim/Assets/Models/Roads/Demonic Stone Road.glb";
        internal const string PavedModel = "Content/Life Sim/Assets/Models/Build Mode/Medieval Tavern/Tavern Stone Path.glb";

        internal const float DirtWidth = 52f;
        // How far a dirt tile runs past each end of its stretch, so neighbours overlap.
        public const float DirtOverhang = 4f;
        const float PavedOverhang = 1f;
        internal const float PavedWidth = 64f;
        internal const string FrontPathName = "Front Path";
        internal const float FrontPathWidth = .95f * PracticeMath.UnitsPerMeter;

        static readonly BoundingBox DirtBounds;
        static readonly BoundingBox PavedBounds;

        static RoadTile()
        {
            DirtBounds = new BoundingBox(new Vector3(-1.50000048f, -0.04912016f, -1.50000024f), new Vector3(1.50000012f, 0.07837323f, 1.50821435f));
            PavedBounds = new BoundingBox(new Vector3(-1.23075f, 0f, -2.44607f), new Vector3(1.23075f, 0.13604f, 2.44607f));
        }

        internal static BuildingItem Create(Vector2 Position, Vector2 Delta, bool Paved, VillageTheme Theme)
        {
            BoundingBox Bounds = DirtBounds;
            BuildingItem Tile = new BuildingItem();
            Tile.Kind = BuildingKind.Floor;
            Tile.Interaction = "Dirt Road";
            Tile.Model = Theme switch
            {
                VillageTheme.Tavern => TavernDirtModel,
                VillageTheme.Demonic => DemonicModel,
                _ => DirtModel,
            };
            Tile.Width = DirtWidth;
            Tile.Length = Delta.Length() + DirtOverhang * 2f;
            Tile.Height = 8f;
            Tile.Position = new Vector3(Position, 0f);
            Tile.Angle = MathF.Atan2(-Delta.X, Delta.Y);
            Tile.Swatch = new Vector3(0.54f, 0.47f, 0.37f);
            if (Paved)
            {
                Tile.Interaction = "Paved Road";
                if (Theme == VillageTheme.Tavern)
                {
                    Tile.Model = PavedModel;
                    Bounds = PavedBounds;
                }
                Tile.Width = PavedWidth;
                Tile.Length = Delta.Length() + PavedOverhang * 2f;
                Tile.Swatch = new Vector3(0.58f, 0.55f, 0.49f);
            }

            Tile.ModelMeters = Bounds.Max.Y - Bounds.Min.Y;
            Tile.ModelShift = -(Bounds.Max + Bounds.Min) * 0.5f;
            Tile.ModelShift.Y = 0f;
            return Tile;
        }

        // The roads and paths drawn as one continuous strip on the ground instead of their tile models.
        public static bool IsStrip(BuildingItem Piece)
        {
            if (Piece.Interaction == FrontPathName)
            {
                return true;
            }

            if (Piece.Interaction != "Dirt Road" && Piece.Interaction != "Paved Road")
            {
                return false;
            }

            return Piece.Model == DirtModel || Piece.Model == CartTrackModel || Piece.Model == TavernDirtModel || Piece.Model == PavedModel;
        }

        public static bool IsCartTrack(BuildingItem Piece)
        {
            return Piece.Model == CartTrackModel;
        }

        // Which look of WorldRoads the strip of this road takes.
        public static WorldRoads.Kinds GetKind(BuildingItem Piece)
        {
            if (Piece.Interaction == FrontPathName)
            {
                return WorldRoads.Kinds.FrontPath;
            }

            if (Piece.Interaction == "Paved Road")
            {
                if (Piece.Model == PavedModel)
                {
                    return WorldRoads.Kinds.StoneStreet;
                }

                return WorldRoads.Kinds.DirtStreet;
            }

            if (IsCartTrack(Piece))
            {
                return WorldRoads.Kinds.CartTrack;
            }

            return WorldRoads.Kinds.DirtRoad;
        }

        // How far a tile runs past each end of its stretch, so neighbors overlap.
        public static float GetOverhang(BuildingItem Piece)
        {
            switch (Piece.Interaction)
            {
                case FrontPathName:
                    return 0f;

                case "Paved Road":
                    return PavedOverhang;

                default:
                    return DirtOverhang;
            }
        }

        internal static VillageTheme ThemeOf(BuildingItem Tile)
        {
            if (Tile.Model == DemonicModel)
            {
                return VillageTheme.Demonic;
            }
            if (Tile.Model == DirtModel)
            {
                return VillageTheme.Abandoned;
            }
            return VillageTheme.Tavern;
        }

        internal static bool IsTile(BuildingItem Piece)
        {
            return Piece != null && RoadTravel.Area(Piece) != NavArea.Ground
                && (Piece.Model == DirtModel || Piece.Model == CartTrackModel || Piece.Model == PavedModel || Piece.Model == TavernDirtModel || Piece.Model == DemonicModel);
        }

        internal static bool GetGroundPose(BuildingItem Tile, Vector3 Shift, HeightField Ground, Structure Owner, out Matrix World)
        {
            World = Matrix.Identity;
            Vector2 FieldPosition = new Vector2(Tile.Position.X, Tile.Position.Y);
            MapInfo GroundChunk = null;
            if (Owner != null)
            {
                float WorldX = Convert.ToSingle(Owner.OriginX) + FieldPosition.X;
                float WorldZ = Convert.ToSingle(Owner.OriginY) + FieldPosition.Y;
                GroundChunk = ChunkCross.At(WorldX, WorldZ);
                Ground = null;
                if (GroundChunk != null)
                {
                    Ground = GroundChunk.Heights;
                    FieldPosition = new Vector2(WorldX - GroundChunk.MapMapContainer.OffsetX, WorldZ - GroundChunk.MapMapContainer.OffsetY);
                }
            }

            Vector3 Feet = new Vector3(Tile.Position.X, Tile.Position.Z, Tile.Position.Y) + Shift;
            float SlopeX = 0f;
            float SlopeZ = 0f;
            if (Ground != null && Ground.Sample(FieldPosition.X, FieldPosition.Y, out float Height, out SlopeX, out SlopeZ))
            {
                Feet.Y = Height + Shift.Y;
                if (Tile.Interaction == "Ford")
                {
                    // The submerged path follows the actual bed. Raised road art belongs on its dry approaches.
                    if (Height <= Ocean.Level)
                    {
                        return false;
                    }
                    if (GroundChunk == null)
                    {
                        Vector3 WorldFeet = WorldAnchor.Absolute(Feet);
                        GroundChunk = ChunkCross.At(WorldFeet.X, WorldFeet.Z);
                    }
                    if (GroundChunk != null && GroundChunk.Water != null)
                    {
                        foreach (WaterVolume CrossingWater in GroundChunk.Water)
                        {
                            if (CrossingWater != null && CrossingWater.Covers(Ground, FieldPosition.X, FieldPosition.Y))
                            {
                                return false;
                            }
                        }
                    }
                }
            }

            World = Pose(Tile, Feet, SlopeX, SlopeZ);
            return true;
        }

        internal static Matrix Pose(BuildingItem Piece, Vector3 Origin, float SlopeX, float SlopeZ)
        {
            BoundingBox Bounds = DirtBounds;
            float VerticalScale = 22f;
            if (Piece.Model == PavedModel)
            {
                Bounds = PavedBounds;
                VerticalScale = 19f;
            }

            Vector3 Dimensions = Bounds.Max - Bounds.Min;
            Matrix Placement = Matrix.CreateRotationY(-Piece.Angle);
            // Follow the terrain plane while keeping the tile's horizontal footprint on the road.
            Vector3 Right = Placement.Right;
            Vector3 Back = Placement.Backward;
            Right.Y = SlopeX * Right.X + SlopeZ * Right.Z;
            Back.Y = SlopeX * Back.X + SlopeZ * Back.Z;
            Placement.Right = Right;
            Placement.Backward = Back;
            Placement.Translation = Origin;
            Placement.M42 += 0.45f;
            Vector3 Scale = new Vector3(Piece.Width / Dimensions.X, VerticalScale, Piece.Length / Dimensions.Z);
            return Matrix.CreateTranslation(Piece.ModelShift) * Matrix.CreateScale(Scale) * Placement;
        }
    }
}
