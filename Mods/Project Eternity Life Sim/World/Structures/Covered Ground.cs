using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground one piece of a structure stands over, in the frame of the structure. Plants and grass leave it alone.
    public struct CoveredGround
    {
        public LotRect Area;
        // A floor or a road without anything standing on it: a plant beside it can lean over it, but not over a wall, whose other side is a room.
        public bool IsOpenFloor;

        public CoveredGround(BoxVolume Volume, bool IsOpenFloor)
        {
            Area = new LotRect(new Vector2(Volume.Position.X, Volume.Position.Y), new Vector2(Volume.Width, Volume.Length) * 0.5f, Volume.Angle);
            this.IsOpenFloor = IsOpenFloor;
        }

        public CoveredGround(BuildingItem Piece)
            : this(Piece.Reach(), Piece.Kind == BuildingKind.Floor || Piece.Kind == BuildingKind.FlimsyFloor)
        {
        }

        // One part of the ground its model stands over, given in the meters of the model.
        private CoveredGround(BuildingItem Piece, SurfaceItem Surface, LotRect ModelArea)
        {
            BoxVolume Body = Piece.Body;
            Vector3 Scale = Surface.ModelScale(Body);
            Vector2 InPiece = new Vector2((ModelArea.Center.X + Piece.ModelShift.X) * Scale.X, (ModelArea.Center.Y + Piece.ModelShift.Z) * Scale.Z);
            Vector2 InStructure = new Vector2(Body.Position.X, Body.Position.Y) + Vector2.Transform(InPiece, Matrix.CreateRotationZ(Body.Angle));
            Area = new LotRect(InStructure, new Vector2(ModelArea.Half.X * Scale.X, ModelArea.Half.Y * Scale.Z), Body.Angle);
            IsOpenFloor = Piece.Kind == BuildingKind.Floor || Piece.Kind == BuildingKind.FlimsyFloor;
        }

        public CoveredGround(BinaryReader BR)
        {
            Area = new LotRect(new Vector2(BR.ReadSingle(), BR.ReadSingle()), new Vector2(BR.ReadSingle(), BR.ReadSingle()), BR.ReadSingle());
            IsOpenFloor = BR.ReadBoolean();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Area.Center.X);
            BW.Write(Area.Center.Y);
            BW.Write(Area.Half.X);
            BW.Write(Area.Half.Y);
            BW.Write(Area.Angle);
            BW.Write(IsOpenFloor);
        }

        // Whether a plant that spreads this far from its foot would grow into it.
        public bool IsReached(float X, float Y, float PlantReach)
        {
            // Most places are far from most pieces: those are told apart before the exact distance.
            float FarthestReach = Area.Half.X + Area.Half.Y + PlantReach;
            if (MathF.Abs(X - Area.Center.X) > FarthestReach || MathF.Abs(Y - Area.Center.Y) > FarthestReach)
            {
                return false;
            }

            float Distance = Area.SignedDistance(X, Y);
            if (IsOpenFloor)
            {
                return Distance <= 0f;
            }

            return Distance <= PlantReach;
        }

        // What the pieces of a structure cover, without those that lie wholly under another one: a roof often covers all the walls and floors of a house.
        public static List<CoveredGround> GetCoveredBy(List<BuildingItem> ListBuilding, List<FurnitureItem> ListFurniture)
        {
            List<CoveredGround> ListEveryPiece = new List<CoveredGround>();
            foreach (BuildingItem Piece in ListBuilding)
            {
                // A piece of a cellar is under the ground.
                if (Piece.Floor >= 0)
                {
                    AddPiece(Piece, ListEveryPiece);
                }
            }

            foreach (FurnitureItem Furnishing in ListFurniture)
            {
                // Nothing grows on the steps of a dungeon's entrance.
                if (IsEntrance(Furnishing))
                {
                    ListEveryPiece.Add(new CoveredGround(Furnishing.Body, true));
                }
            }

            ListEveryPiece.Sort(CompareSizes);
            List<CoveredGround> ListCovered = new List<CoveredGround>();
            foreach (CoveredGround PieceGround in ListEveryPiece)
            {
                if (!PieceGround.IsUnderOneOf(ListCovered))
                {
                    ListCovered.Add(PieceGround);
                }
            }

            return ListCovered;
        }

        private static void AddPiece(BuildingItem Piece, List<CoveredGround> ListEveryPiece)
        {
            SurfaceItem Surface = WallCatalog.FittedModel(Piece.Model);
            if (Surface != null && Surface.IsVeil)
            {
                return;
            }

            if (Surface == null || Surface.GetGroundAreas().Count == 0)
            {
                ListEveryPiece.Add(new CoveredGround(Piece));
                return;
            }

            foreach (LotRect ModelArea in Surface.GetGroundAreas())
            {
                ListEveryPiece.Add(new CoveredGround(Piece, Surface, ModelArea));
            }
        }

        public static bool IsEntrance(FurnitureItem Furnishing)
        {
            return Furnishing.Interaction == "Dungeon Gate" || DungeonStairs.IsDoorway(Furnishing.Interaction);
        }

        // The largest first.
        private static int CompareSizes(CoveredGround First, CoveredGround Second)
        {
            return (Second.Area.Half.X * Second.Area.Half.Y).CompareTo(First.Area.Half.X * First.Area.Half.Y);
        }

        private bool IsUnderOneOf(List<CoveredGround> ListLarger)
        {
            foreach (CoveredGround Larger in ListLarger)
            {
                // A wall on a terrace still keeps the plants farther than the terrace does.
                if ((IsOpenFloor || !Larger.IsOpenFloor) && Larger.Holds(Area))
                {
                    return true;
                }
            }

            return false;
        }

        private bool Holds(LotRect Smaller)
        {
            Vector2 Along = new Vector2(MathF.Cos(Smaller.Angle), MathF.Sin(Smaller.Angle)) * Smaller.Half.X;
            Vector2 Across = new Vector2(-MathF.Sin(Smaller.Angle), MathF.Cos(Smaller.Angle)) * Smaller.Half.Y;
            return HoldsPoint(Smaller.Center + Along + Across) && HoldsPoint(Smaller.Center + Along - Across)
                && HoldsPoint(Smaller.Center - Along + Across) && HoldsPoint(Smaller.Center - Along - Across);
        }

        private bool HoldsPoint(Vector2 Corner)
        {
            return Area.SignedDistance(Corner.X, Corner.Y) <= StructureWorld.Touch;
        }
    }
}
