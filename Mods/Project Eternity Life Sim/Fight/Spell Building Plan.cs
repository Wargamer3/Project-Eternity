using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The pieces of what a spell raises, around the middle of its ground, with the door on the side of the negative Y.
    public sealed class SpellBuildingPlan
    {
        private const float Meter = PracticeMath.UnitsPerMeter;
        private const float Tile = 32f;
        // The walls of the manor go past its floor by that much.
        private const float ManorMargin = 14f;
        private const float PotteryReach = 24f;
        private static readonly Vector3 FoundationColor = new Vector3(.34f, .31f, .28f);

        public readonly List<BuildingItem> ListBuilding;
        public readonly List<FurnitureItem> ListFurniture;
        // The middle of the ground it takes, and half its size.
        public readonly Vector2 Middle;
        public readonly Vector2 Half;

        private SpellBuildingPlan(List<BuildingItem> ListBuilding, List<FurnitureItem> ListFurniture, Vector2 Middle, Vector2 Half)
        {
            this.ListBuilding = ListBuilding;
            this.ListFurniture = ListFurniture;
            this.Middle = Middle;
            this.Half = Half;
        }

        // Half the size of the ground it takes.
        public static Vector2 GetHalf(SpellBuilding.Buildings Building)
        {
            switch (Building)
            {
                case SpellBuilding.Buildings.Cabin:
                    return new Vector2(CottageLayout.BroadPadHalfWidth, CottageLayout.BroadPadHalfDepth) * Meter;

                case SpellBuilding.Buildings.Manor:
                    return new Vector2(TavernLayout.HalfWidth, (TavernLayout.HalfDepth + TavernLayout.PorchDistance) * .5f) + new Vector2(ManorMargin);

                default:
                    return new Vector2(PotteryReach);
            }
        }

        // Null when its models are missing.
        public static SpellBuildingPlan Create(SpellBuilding.Buildings Building)
        {
            switch (Building)
            {
                case SpellBuilding.Buildings.Cabin:
                    return CreateCabin();

                case SpellBuilding.Buildings.Manor:
                    return CreateManor();

                default:
                    return CreatePottery();
            }
        }

        // Two beds, a table and a light.
        private static SpellBuildingPlan CreateCabin()
        {
            CottageLayout Cabin = new CottageLayout();
            if (!Cabin.BuildBroadFront())
            {
                return null;
            }

            AddFoundation(Cabin.Buildings);
            Vector2 Middle = new Vector2(0f, CottageLayout.BroadCenterZ) * Meter;
            return new SpellBuildingPlan(Cabin.Buildings, Cabin.Furniture, Middle, GetHalf(SpellBuilding.Buildings.Cabin));
        }

        // The two floors of a great house: a hall with a fire, and two rooms of beds upstairs.
        private static SpellBuildingPlan CreateManor()
        {
            TavernLayout Manor = new TavernLayout();
            if (!Manor.Complete)
            {
                return null;
            }

            List<FurnitureItem> ListFurniture = new List<FurnitureItem>();
            foreach (FurnitureItem Piece in Manor.Furniture)
            {
                if (!IsFromTavern(Piece))
                {
                    ListFurniture.Add(Piece);
                }
            }

            AddFoundation(Manor.Buildings);
            // Its porch goes farther than its back wall.
            Vector2 Middle = new Vector2(0f, (TavernLayout.HalfDepth - TavernLayout.PorchDistance) * .5f);
            return new SpellBuildingPlan(Manor.Buildings, ListFurniture, Middle, GetHalf(SpellBuilding.Buildings.Manor));
        }

        // The houses of the world stand on ground leveled for them, and nobody walks on the boards of their ground floor but on that ground. A house of a spell brings a block
        // of stone in its place.
        private static void AddFoundation(List<BuildingItem> ListBuilding)
        {
            Vector2 Low = new Vector2(float.MaxValue);
            Vector2 High = new Vector2(float.MinValue);
            float Top = float.MinValue;
            foreach (BuildingItem Piece in ListBuilding)
            {
                if (Piece.Kind != BuildingKind.Floor || Piece.Floor > 0)
                {
                    continue;
                }

                Vector2 Place = new Vector2(Piece.Position.X, Piece.Position.Y);
                Vector2 PieceHalf = new Vector2(Piece.Width, Piece.Length) * .5f;
                Low = Vector2.Min(Low, Place - PieceHalf);
                High = Vector2.Max(High, Place + PieceHalf);
                Top = System.Math.Max(Top, Piece.Position.Z + Piece.Height);
            }

            // As deep as the ground can fall away under it.
            float Height = PracticeMath.ToUnits(SpellBuildingSite.UnevenFeet) + 4f;
            BuildingItem Foundation = new BuildingItem();
            Foundation.Kind = BuildingKind.Floor;
            Foundation.Width = High.X - Low.X;
            Foundation.Length = High.Y - Low.Y;
            Foundation.Height = Height;
            Foundation.Position = new Vector3((Low + High) * .5f, Top - Height - .1f);
            Foundation.Swatch = FoundationColor;
            ListBuilding.Add(Foundation);
        }

        // What only a tavern has: its bar and its casks.
        private static bool IsFromTavern(FurnitureItem Piece)
        {
            string Name = Piece.Interaction;
            return Name.Contains("Bar Counter") || Name.Contains("Barrel") || Name.Contains("Cask");
        }

        private static SpellBuildingPlan CreatePottery()
        {
            List<BuildingItem> ListBuilding = new List<BuildingItem>();
            List<FurnitureItem> ListFurniture = new List<FurnitureItem>();
            AddFurniture(ListFurniture, ListBuilding, "Hearthvale Floor Pot", Vector2.Zero, 0);
            return new SpellBuildingPlan(ListBuilding, ListFurniture, Vector2.Zero, GetHalf(SpellBuilding.Buildings.Pottery));
        }

        // Leaves the piece out when it has no room.
        private static void AddFurniture(List<FurnitureItem> ListFurniture, List<BuildingItem> ListBuilding, string PieceName, Vector2 Place, int Floor)
        {
            Vector3 At = new Vector3(Place, 0f);
            BuildResult Placement = BuildPlan.Commit(PieceName, At, At, false, Floor, false, Tile, ListFurniture, ListBuilding);
            if (Placement.Valid)
            {
                ListFurniture.AddRange(Placement.AddFurniture);
            }
        }

        // Turns the pieces around their origin and puts them on the level of the ground.
        public void Turn(float Angle, float Level)
        {
            foreach (BuildingItem Building in ListBuilding)
            {
                TurnPiece(Building, Angle, Level);
            }

            foreach (FurnitureItem Furniture in ListFurniture)
            {
                TurnPiece(Furniture, Angle, Level);
            }
        }

        private static void TurnPiece(PlacedPiece Piece, float Angle, float Level)
        {
            Vector2 Along = new Vector2(System.MathF.Cos(Angle), System.MathF.Sin(Angle));
            Vector2 Inward = new Vector2(-Along.Y, Along.X);
            Piece.Position = new Vector3(Along * Piece.Position.X + Inward * Piece.Position.Y, Piece.Position.Z + Level);
            Piece.Angle += Angle;
        }
    }
}
