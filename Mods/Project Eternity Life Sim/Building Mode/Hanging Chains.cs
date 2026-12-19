using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal enum HangingKinds { Chain, Fitting, Lantern, Sign }

    internal sealed class HangingMount
    {
        internal readonly HangingKinds Kind;
        internal readonly Vector3 First;
        internal readonly Vector3 Second;
        internal readonly float TopTurn;
        internal readonly float BottomTurn;

        internal HangingMount(HangingKinds Kind, Vector3 First, Vector3 Second, float TopTurn = 0f, float BottomTurn = 0f)
        {
            this.Kind = Kind;
            this.First = First;
            this.Second = Second;
            this.TopTurn = TopTurn;
            this.BottomTurn = BottomTurn;
        }
    }

    internal static class HangingChains
    {
        internal const string LanternName = "Hearthvale Chain-Hung Lantern";
        internal const string SignName = "Hearthvale Chain-Hung Tavern Sign";
        const float SignSpan = 1.483295f;
        const float JointTolerance = .12f;
        const float SignFitTolerance = .8f;

        internal static string Place(FurnitureItem Piece, CatalogItem Card, Vector3 Cursor, float Tile, IList<FurnitureItem> Furniture,
            IList<BuildingItem> Buildings, MapInfo.PieceSelection Selection)
        {
            HangingMount Mount = Card.Hanging;
            if (Mount.Kind == HangingKinds.Sign)
            {
                return PlaceSign(Piece, Mount, Cursor, Tile, Furniture, Buildings, Selection);
            }

            FurnitureItem Support = null;
            if (Mount.Kind != HangingKinds.Fitting)
            {
                Support = ChainBelowCursor(Piece, Cursor, Tile, Furniture, Mount.Kind == HangingKinds.Chain);
            }

            if (Support != null)
            {
                if (Mount.Kind == HangingKinds.Chain)
                {
                    HangingMount UpperMount = MountOf(Support);
                    Piece.Angle = MathHelper.WrapAngle(Support.Angle + UpperMount.BottomTurn - Mount.TopTurn + MathHelper.PiOver2);
                }
                Piece.Position = Tail(Support, Mount.Kind == HangingKinds.Chain) - Offset(Piece, Mount.First);
            }
            else
            {
                if (Mount.Kind == HangingKinds.Lantern)
                {
                    return "Aim at the free end of a chain";
                }
                if (!UpperSupport(Piece, Cursor, Tile, Buildings, out Vector3 Anchor))
                {
                    return "Aim beneath a beam or an upper floor";
                }
                Vector3 Crown = Mount.First;
                Crown.Y = Piece.ModelMeters;
                Piece.Position = Anchor - Offset(Piece, Crown);
                AlignSignSpacing(Piece, Crown, Anchor, Tile, Furniture, Buildings);
            }

            return PlacementObstruction(Piece, Support, null, Furniture, Buildings, Selection);
        }

        static void AlignSignSpacing(FurnitureItem Piece, Vector3 Crown, Vector3 Anchor, float Tile, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings)
        {
            if (Furniture == null)
            {
                return;
            }

            Vector3 End = Tail(Piece, false);
            float SignDistance = SignSpan * Tile;
            float BestChange = Tile * .09f;
            Vector3 Best = Piece.Position;
            foreach (FurnitureItem Chain in Furniture)
            {
                if (Chain == Piece || Chain.Floor != Piece.Floor || !IsChain(MountOf(Chain)))
                {
                    continue;
                }

                Vector3 Other = Tail(Chain, false);
                Vector3 Direction = End - Other;
                if (MathF.Abs(Direction.Z) > .25f)
                {
                    continue;
                }
                Direction.Z = 0f;
                float Distance = Direction.Length();
                float Change = SignDistance - Distance;
                if (MathF.Abs(Change) >= BestChange)
                {
                    continue;
                }

                Vector3 Aim = Anchor + Direction * (Change / Distance);
                if (UpperSupport(Piece, Aim, Tile, Buildings, out Vector3 Adjusted) && MathF.Abs(Adjusted.Z - Anchor.Z) <= .05f
                    && MathF.Abs(MathF.Sqrt(DistanceSquared2D(Other, End + Adjusted - Anchor)) - SignDistance) <= .2f)
                {
                    BestChange = MathF.Abs(Change);
                    Best = Adjusted - Offset(Piece, Crown);
                }
            }
            Piece.Position = Best;
        }

        static FurnitureItem ChainBelowCursor(FurnitureItem Piece, Vector3 Cursor, float Tile, IList<FurnitureItem> Furniture, bool ChainContact)
        {
            FurnitureItem Support = null;
            if (Furniture == null)
            {
                return Support;
            }

            float Nearest = Tile * Tile * .0625f;
            float Lowest = float.PositiveInfinity;
            foreach (FurnitureItem Chain in Furniture)
            {
                if (Chain == Piece || Chain.Floor != Piece.Floor || !IsChain(MountOf(Chain)))
                {
                    continue;
                }

                Vector3 End = Tail(Chain, ChainContact);
                float Distance = DistanceSquared2D(End, Cursor);
                if (Distance < Nearest - .01f || (Support != null && Distance <= Nearest + .01f && End.Z < Lowest))
                {
                    Support = Chain;
                    Nearest = Distance;
                    Lowest = End.Z;
                }
            }
            return Support;
        }

        static bool UpperSupport(FurnitureItem Piece, Vector3 Cursor, float Tile, IList<BuildingItem> Buildings, out Vector3 Anchor, BuildingItem Removed = null)
        {
            return UpperSupport(Piece, Cursor, Tile, Buildings, out Anchor, out _, Removed, false);
        }

        static bool UpperSupport(FurnitureItem Piece, Vector3 Cursor, float Tile, IList<BuildingItem> Buildings, out Vector3 Anchor, out BuildingItem Host, BuildingItem Removed, bool AtCrown)
        {
            Anchor = new Vector3(0f, 0f, float.PositiveInfinity);
            Host = null;
            if (Buildings == null)
            {
                return false;
            }

            float Lowest = float.NegativeInfinity;
            float Highest = float.PositiveInfinity;
            if (AtCrown)
            {
                Lowest = Cursor.Z - JointTolerance;
                Highest = Cursor.Z + JointTolerance;
            }
            foreach (BuildingItem Surface in Buildings)
            {
                if (Surface != Removed && Surface.Kind == BuildingKind.Floor && Surface.Floor > Piece.Floor && Surface.Position.Z < Anchor.Z
                    && Surface.Position.Z >= Lowest && Surface.Position.Z <= Highest
                    && float.IsFinite(Surface.WalkHeightAt(Cursor.X, Cursor.Y)))
                {
                    Anchor = new Vector3(Cursor.X, Cursor.Y, Surface.Position.Z);
                    Host = Surface;
                }
            }

            float Ceiling = MathF.Min(Highest, Anchor.Z);
            float NearestBeam = Tile * Tile * .04f;
            Vector3 BeamAnchor = new Vector3(0f, 0f, float.PositiveInfinity);
            foreach (BuildingItem Beam in Buildings)
            {
                if (Beam == Removed || Beam.Kind != BuildingKind.OverheadBeam || Beam.Floor != Piece.Floor)
                {
                    continue;
                }
                bool HasModelSolid = false;
                foreach (BoxVolume Solid in Beam.ModelSolids())
                {
                    HasModelSolid = true;
                    if (CheckBeam(Solid, Cursor, Lowest, Ceiling, ref BeamAnchor, ref NearestBeam))
                    {
                        Host = Beam;
                    }
                }
                if (!HasModelSolid && CheckBeam(Beam.Body, Cursor, Lowest, Ceiling, ref BeamAnchor, ref NearestBeam))
                {
                    Host = Beam;
                }
            }

            if (float.IsFinite(BeamAnchor.Z))
            {
                Anchor = BeamAnchor;
            }
            return float.IsFinite(Anchor.Z);
        }

        static bool CheckBeam(BoxVolume Beam, Vector3 Cursor, float Lowest, float Ceiling, ref Vector3 BestAnchor, ref float Nearest)
        {
            if (Beam.Position.Z < Lowest || Beam.Position.Z > Ceiling)
            {
                return false;
            }

            Beam.MapToLocal(Cursor.X, Cursor.Y, out float Across, out float Along);
            float HalfSpan = Beam.Length * .5f;
            float HalfWidth = Beam.Width * .5f;
            float DistanceAlong = MathF.Max(0f, MathF.Abs(Along) - HalfSpan);
            float DistanceAcross = MathF.Max(0f, MathF.Abs(Across) - HalfWidth);
            float Distance = DistanceAlong * DistanceAlong + DistanceAcross * DistanceAcross;
            if (Distance > Nearest || (Distance == Nearest && Beam.Position.Z >= BestAnchor.Z))
            {
                return false;
            }

            Vector3 Direction = new Vector3(-MathF.Sin(Beam.Angle), MathF.Cos(Beam.Angle), 0f);
            BestAnchor = Beam.Position + Direction * MathHelper.Clamp(Along, -HalfSpan, HalfSpan);
            Nearest = Distance;
            return true;
        }

        static string PlaceSign(FurnitureItem Piece, HangingMount Mount, Vector3 Cursor, float Tile, IList<FurnitureItem> Furniture,
            IList<BuildingItem> Buildings, MapInfo.PieceSelection Selection)
        {
            if (Furniture == null)
            {
                return "Hang two chain ends for the sign";
            }

            float Scale = ScaleOf(Piece);
            float Span = SignSpan * Scale;
            float Nearest = Tile * Tile * .36f;
            FurnitureItem First = null;
            FurnitureItem Second = null;
            Vector3 FirstTail = Vector3.Zero;
            Vector3 SecondTail = Vector3.Zero;
            for (int F = 0; F < Furniture.Count; F++)
            {
                FurnitureItem Left = Furniture[F];
                if (Left.Floor != Piece.Floor || !IsChain(MountOf(Left)))
                {
                    continue;
                }

                Vector3 LeftTail = Tail(Left, false);
                for (int S = F + 1; S < Furniture.Count; S++)
                {
                    FurnitureItem Right = Furniture[S];
                    if (Right.Floor != Piece.Floor || !IsChain(MountOf(Right)))
                    {
                        continue;
                    }

                    Vector3 RightTail = Tail(Right, false);
                    float Distance = DistanceSquared2D((LeftTail + RightTail) * .5f, Cursor);
                    if (Distance >= Nearest || MathF.Abs(LeftTail.Z - RightTail.Z) > .25f || MathF.Abs(MathF.Sqrt(DistanceSquared2D(LeftTail, RightTail)) - Span) > SignFitTolerance)
                    {
                        continue;
                    }

                    First = Left;
                    Second = Right;
                    FirstTail = LeftTail;
                    SecondTail = RightTail;
                    Nearest = Distance;
                }
            }
            if (First == null)
            {
                return "Aim between two level chain ends about 1.48 m apart";
            }

            Vector3 Along = SecondTail - FirstTail;
            float Angle = MathF.Atan2(-Along.X, Along.Y);
            if (MathF.Abs(MathHelper.WrapAngle(Angle - Piece.Angle)) > MathHelper.PiOver2)
            {
                Angle = MathHelper.WrapAngle(Angle + MathHelper.Pi);
            }
            Piece.Angle = Angle;
            Piece.Position = (FirstTail + SecondTail - Offset(Piece, Mount.First) - Offset(Piece, Mount.Second)) * .5f;
            return PlacementObstruction(Piece, First, Second, Furniture, Buildings, Selection);
        }

        static string PlacementObstruction(FurnitureItem Piece, FurnitureItem First, FurnitureItem Second, IList<FurnitureItem> Furniture,
            IList<BuildingItem> Buildings, MapInfo.PieceSelection Selection)
        {
            BoxVolume Body = Piece.Body;
            float Ground = float.NegativeInfinity;
            if (Piece.Floor == 0 && Selection != null && Selection.Chunk.Heights != null)
            {
                Vector3 Cell = Selection.ToChunk(Piece.Position);
                Ground = HeightField.Feet(Selection.Chunk, Cell.X, Cell.Y);
            }
            if (Buildings != null)
            {
                foreach (BuildingItem Building in Buildings)
                {
                    if ((Building.Kind == BuildingKind.Floor || Building.Kind == BuildingKind.Stairs) && Building.Floor == Piece.Floor)
                    {
                        Ground = MathF.Max(Ground, HighestSurfaceUnder(Body, Building));
                    }
                    if ((Building.Kind == BuildingKind.Wall || Building.Kind == BuildingKind.Door || Building.Kind == BuildingKind.Window
                        || Building.Kind == BuildingKind.Floor || Building.Kind == BuildingKind.Beam || Building.Kind == BuildingKind.OverheadBeam)
                        && BuildPlan.VolumesOverlap(Body, Building.Body, .15f))
                    {
                        return "Keep the chain clear of the wall, floor or beam";
                    }
                }
            }
            if (!float.IsFinite(Ground))
            {
                Ground = BuildFloor.Surface(Piece.Floor);
            }
            if (Body.Position.Z < Ground + PhysicsManager.CharacterLength + PhysicsManager.CharacterMargin + .35f)
            {
                return "Not enough walking clearance below";
            }
            if (Furniture != null)
            {
                foreach (FurnitureItem Other in Furniture)
                {
                    if (Other != Piece && Other != First && Other != Second && BuildPlan.VolumesOverlap(Body, Other.Body, .15f))
                    {
                        return "Something blocks the hanger";
                    }
                }
            }
            return null;
        }

        static float HighestSurfaceUnder(BoxVolume Body, BuildingItem Surface)
        {
            float C = MathF.Cos(Body.Angle);
            float S = MathF.Sin(Body.Angle);
            Vector2 HalfWidth = new Vector2(C, S) * (Body.Width * .5f);
            Vector2 HalfDepth = new Vector2(-S, C) * (Body.Length * .5f);
            float Highest = float.NegativeInfinity;
            Vector2 Center = new Vector2(Body.Position.X, Body.Position.Y);
            for (int X = -1; X <= 1; X++)
            {
                for (int Y = -1; Y <= 1; Y++)
                {
                    Vector2 Point = Center + HalfWidth * X + HalfDepth * Y;
                    Highest = MathF.Max(Highest, Surface.WalkHeightAt(Point.X, Point.Y));
                }
            }
            return Highest;
        }

        internal static FurnitureItem UnsupportedAfterRemoving(BuildingItem Removed, IList<FurnitureItem> Furniture, IList<BuildingItem> Buildings)
        {
            BuildingItem[] Host = new BuildingItem[] { Removed };
            foreach (FurnitureItem Chain in Furniture)
            {
                HangingMount Mount = MountOf(Chain);
                if (!IsChain(Mount))
                {
                    continue;
                }

                Vector3 Crown = Mount.First;
                Crown.Y = Chain.ModelMeters;
                Vector3 Point = Chain.Position + Offset(Chain, Crown);
                if (!UpperSupport(Chain, Point, 32f, Host, out Vector3 Original)
                    || Vector3.DistanceSquared(Original, Point) > JointTolerance * JointTolerance)
                {
                    continue;
                }
                if (!UpperSupport(Chain, Point, 32f, Buildings, out Vector3 Remaining, Removed)
                    || Vector3.DistanceSquared(Remaining, Point) > JointTolerance * JointTolerance)
                {
                    return Chain;
                }
            }
            return null;
        }

        internal static BuildingItem CrownSupport(FurnitureItem Piece, float Tile, IList<BuildingItem> Buildings)
        {
            HangingMount Mount = MountOf(Piece);
            if (!IsChain(Mount))
            {
                return null;
            }
            Vector3 Crown = Mount.First;
            Crown.Y = Piece.ModelMeters;
            Vector3 Point = Piece.Position + Offset(Piece, Crown);
            if (UpperSupport(Piece, Point, Tile, Buildings, out Vector3 Anchor, out BuildingItem Host, null, true) && Vector3.DistanceSquared(Point, Anchor) <= JointTolerance * JointTolerance)
            {
                return Host;
            }
            return null;
        }

        internal static bool IsMounted(FurnitureItem Piece)
        {
            return MountOf(Piece) != null;
        }

        internal static FurnitureItem UnsupportedAfterRemoving(FurnitureItem Support, IList<FurnitureItem> Furniture)
        {
            if (Furniture == null || !IsChain(MountOf(Support)))
            {
                return null;
            }

            Vector3 ChainTail = Tail(Support, true);
            Vector3 PropTail = Tail(Support, false);
            foreach (FurnitureItem Child in Furniture)
            {
                if (AtJoint(Support, Child, ChainTail, PropTail))
                {
                    return Child;
                }
            }
            return null;
        }

        internal static bool AttachedTo(FurnitureItem Support, FurnitureItem Child)
        {
            return IsChain(MountOf(Support)) && AtJoint(Support, Child, Tail(Support, true), Tail(Support, false));
        }

        internal static void SignSupports(FurnitureItem Sign, IList<FurnitureItem> Furniture, out FurnitureItem First, out FurnitureItem Second)
        {
            HangingMount Mount = MountOf(Sign);
            Vector3 FirstEye = Sign.Position + Offset(Sign, Mount.First);
            Vector3 SecondEye = Sign.Position + Offset(Sign, Mount.Second);
            float FirstGap = SignFitTolerance * SignFitTolerance;
            float SecondGap = FirstGap;
            First = null;
            Second = null;
            foreach (FurnitureItem Chain in Furniture)
            {
                if (Chain.Floor != Sign.Floor || !IsChain(MountOf(Chain)))
                {
                    continue;
                }
                Vector3 End = Tail(Chain, false);
                float Gap = Vector3.DistanceSquared(FirstEye, End);
                if (Gap <= FirstGap)
                {
                    First = Chain;
                    FirstGap = Gap;
                }
                Gap = Vector3.DistanceSquared(SecondEye, End);
                if (Gap <= SecondGap)
                {
                    Second = Chain;
                    SecondGap = Gap;
                }
            }
        }

        static bool AtJoint(FurnitureItem Support, FurnitureItem Child, Vector3 ChainTail, Vector3 PropTail)
        {
            HangingMount Mount = MountOf(Child);
            if (Child == Support || Child.Floor != Support.Floor || Mount == null || Mount.Kind == HangingKinds.Fitting)
            {
                return false;
            }
            Vector3 First = Child.Position + Offset(Child, Mount.First);
            if (Mount.Kind == HangingKinds.Chain)
            {
                return Vector3.DistanceSquared(First, ChainTail) <= JointTolerance * JointTolerance;
            }
            if (Mount.Kind == HangingKinds.Sign)
            {
                Vector3 Second = Child.Position + Offset(Child, Mount.Second);
                return Vector3.DistanceSquared(First, PropTail) <= SignFitTolerance * SignFitTolerance || Vector3.DistanceSquared(Second, PropTail) <= SignFitTolerance * SignFitTolerance;
            }
            return Vector3.DistanceSquared(First, PropTail) <= JointTolerance * JointTolerance;
        }

        static HangingMount MountOf(FurnitureItem Piece)
        {
            CatalogItem Card = BuildCatalog.Find(Piece.Interaction);
            if (Card != null)
            {
                return Card.Hanging;
            }
            return null;
        }

        static bool IsChain(HangingMount Mount)
        {
            return Mount != null && (Mount.Kind == HangingKinds.Chain || Mount.Kind == HangingKinds.Fitting);
        }

        static float ScaleOf(FurnitureItem Piece)
        {
            return Piece.Height / Piece.ModelMeters;
        }

        static Vector3 Tail(FurnitureItem Piece, bool ChainContact)
        {
            Vector3 End = MountOf(Piece).Second;
            if (!ChainContact)
            {
                End.Y = MathF.Max(0f, End.Y - .024f);
            }
            return Piece.Position + Offset(Piece, End);
        }

        static Vector3 Offset(FurnitureItem Piece, Vector3 Point)
        {
            Point = (Point + Piece.ModelShift) * ScaleOf(Piece);
            float C = MathF.Cos(Piece.Angle);
            float S = MathF.Sin(Piece.Angle);
            return new Vector3(Point.X * C - Point.Z * S, Point.X * S + Point.Z * C, Point.Y);
        }

        static float DistanceSquared2D(Vector3 A, Vector3 B)
        {
            return Vector2.DistanceSquared(new Vector2(A.X, A.Y), new Vector2(B.X, B.Y));
        }
    }
}

