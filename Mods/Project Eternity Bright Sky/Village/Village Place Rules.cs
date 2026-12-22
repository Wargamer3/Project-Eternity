using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Where the parts of a village may stand (CEditMap::GetEditPartsAlt, CheckEditParts, CheckEditPartsOnRiver, CheckRiverParts, MagnetParts and
    /// CheckWallEditParts).
    /// </summary>
    public class VillagePlaceRules
    {
        /// <summary>
        /// Less ground or share of ground than this is nothing.
        /// </summary>
        private const float NoSurface = 0.01f;
        private const float HeightTolerance = 0.5f;
        private const int MaximumBaseCount = 16;

        /// <summary>
        /// Parts that snap together do so from this near.
        /// </summary>
        private const float SnapDistance = 50f;

        /// <summary>
        /// Two parts of the same size stack when the one covers this much of the other.
        /// </summary>
        private const float StackShare = 0.6f;
        private const float SameSurface = 1f;
        private const float WallShare = 0.99f;
        private const int MaximumNearCount = 64;

        /// <summary>
        /// CheckPlaceAlt: the highest a part stands, and the highest for the church and the windmill.
        /// </summary>
        private const float MaximumHeight = 200f;
        private const float MaximumTowerHeight = 30f;

        /// <summary>
        /// The height GetEditPartsAlt starts to look for ground from.
        /// </summary>
        public const float LowestHeight = -1000f;

        private readonly VillageMap Map;

        public VillagePlaceRules(VillageMap Map)
        {
            this.Map = Map;
        }

        /// <summary>
        /// GetEditPartsAlt: the highest floor under the part's footprint, over the height the place has.
        /// </summary>
        public float GetHeight(VillagePart Part, Vector3 Position, int Turn)
        {
            float Height = Position.Y;
            Matrix World = VillagePlacedPart.GetWorld(Position, Turn);
            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                Matrix Move = World * Matrix.Invert(ActivePart.GetWorld());
                for (int T = 0; T < Part.Footprint.TriangleCount; ++T)
                {
                    float Lowest;
                    float Highest;
                    float Surface = ActivePart.Part.Floors.GetTriangleOverlap(Vector3.Transform(Part.Footprint.ListCorner[T * 3], Move),
                        Vector3.Transform(Part.Footprint.ListCorner[T * 3 + 1], Move), Vector3.Transform(Part.Footprint.ListCorner[T * 3 + 2], Move), out Lowest,
                        out Highest);
                    if (Surface > NoSurface)
                    {
                        Height = Math.Max(Height, Highest + ActivePart.Position.Y);
                    }
                }
            }

            return VillageArea.RoundHeight(Height);
        }

        /// <summary>
        /// CheckEditParts: nothing in the part's way, all of its footprint on what can carry it, on dry ground but for what needs the river.
        /// </summary>
        public void CheckPart(VillagePart Part, Vector3 Position, int Turn, VillagePlaceCheck Check)
        {
            Check.Clear();
            Matrix World = VillagePlacedPart.GetWorld(Position, Turn);
            float Bottom = Math.Min(Part.Volume.Minimum.Y, Part.RiverArea.Minimum.Y);
            float Top = Math.Max(Part.Volume.Maximum.Y, Part.RiverArea.Maximum.Y);
            float Surface = Part.Footprint.GetSurface();
            float CarriedSurface = 0f;
            float SlopeHeight = 0f;
            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                VillagePart Other = ActivePart.Part;
                Matrix Move = World * Matrix.Invert(ActivePart.GetWorld());
                float HeightOffset = Position.Y - ActivePart.Position.Y;
                if (Top != 0f && Top + HeightOffset > Other.Volume.Minimum.Y && Bottom + HeightOffset < Other.Volume.Maximum.Y)
                {
                    float SmallerSurface = Math.Min(Other.Volume.GetSurface(), Surface);
                    if (SmallerSurface > NoSurface && Other.Volume.GetOverlap(Part.Volume, Move) / SmallerSurface > NoSurface)
                    {
                        Check.IsWasteInWay = Other.Number >= VillagePart.Rock && Other.Number <= VillagePart.Grass;
                        return;
                    }
                }

                float FloorTop = ActivePart.Position.Y + Other.Floors.Maximum.Y;
                float FloorBottom = ActivePart.Position.Y + Other.Floors.Minimum.Y;
                if (Position.Y <= FloorTop && Position.Y >= FloorBottom)
                {
                    float Lowest;
                    float Highest;
                    float FloorSurface = Other.Floors.GetOverlap(Part.Footprint, Move, out Lowest, out Highest);
                    if (FloorSurface > 0f)
                    {
                        SlopeHeight = Highest - Lowest;
                    }

                    if (FloorSurface >= NoSurface && Check.ListBase.Count < MaximumBaseCount)
                    {
                        CarriedSurface += FloorSurface;
                        Check.ListBase.Add(ActivePart);
                    }
                }
            }

            if (!CheckRiverUnder(Part, Position, Turn))
            {
                return;
            }

            if (Part.IsRoof)
            {
                foreach (VillagePlacedPart ActiveBase in Check.ListBase)
                {
                    if (!ActiveBase.Part.IsRoofBase)
                    {
                        return;
                    }
                }
            }

            Check.IsAllowed = Surface <= 0f || (CarriedSurface / Surface >= Part.PlacedShare && SlopeHeight <= Part.BuriedDepth + HeightTolerance);
        }

        /// <summary>
        /// CheckEditPartsOnRiver: the footprint is on dry ground, and all of what has to be over the river is.
        /// </summary>
        public bool CheckRiverUnder(VillagePart Part, Vector3 Position, int Turn)
        {
            VillageRiver River = Map.River;
            Matrix World = VillagePlacedPart.GetWorld(Position, Turn);
            BoundingBox WorldBox = GetWorldBox(Part.Volume, World);
            int FirstColumn;
            int FirstRow;
            int LastColumn;
            int LastRow;
            River.GetCell(WorldBox.Min, out FirstColumn, out FirstRow);
            River.GetCell(WorldBox.Max, out LastColumn, out LastRow);
            float WetSurface = 0f;
            for (int C = FirstColumn; C <= LastColumn; ++C)
            {
                for (int R = FirstRow; R <= LastRow; ++R)
                {
                    if (!River.IsRiver(C, R))
                    {
                        continue;
                    }

                    foreach (VillageRiverPiece ActivePiece in River.GetPieces(C, R))
                    {
                        VillageArea Bed = Map.DicRiverBed[ActivePiece.Shape];
                        Matrix Move = World * Matrix.Invert(ActivePiece.GetWorld());
                        WetSurface += Bed.GetOverlap(Part.RiverArea, Move);
                        if (Bed.GetOverlap(Part.Footprint, Move) > NoSurface)
                        {
                            return false;
                        }
                    }
                }
            }

            return Math.Abs(Part.RiverArea.GetSurface() - WetSurface) <= NoSurface;
        }

        private static BoundingBox GetWorldBox(VillageArea Area, Matrix World)
        {
            Vector3 First = Vector3.Transform(Area.Minimum, World);
            BoundingBox WorldBox = new BoundingBox(First, First);
            foreach (Vector3 ActiveCorner in new BoundingBox(Area.Minimum, Area.Maximum).GetCorners())
            {
                Vector3 WorldCorner = Vector3.Transform(ActiveCorner, World);
                WorldBox.Min = Vector3.Min(WorldBox.Min, WorldCorner);
                WorldBox.Max = Vector3.Max(WorldBox.Max, WorldCorner);
            }

            return WorldBox;
        }

        /// <summary>
        /// CheckRiverParts: the cell is not river yet, and nothing stands where its bed would be.
        /// </summary>
        public bool CheckRiverCell(Vector3 Position)
        {
            VillageRiver River = Map.River;
            int Column;
            int Row;
            if (!River.GetCell(Position, out Column, out Row) || River.IsRiver(Column, Row))
            {
                return false;
            }

            River.SetRiver(Column, Row, true);
            List<VillageRiverPiece> ListPiece = River.GetPieces(Column, Row);
            River.SetRiver(Column, Row, false);
            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                Matrix PartInverse = Matrix.Invert(ActivePart.GetWorld());
                foreach (VillageRiverPiece ActivePiece in ListPiece)
                {
                    if (ActivePart.Part.Footprint.GetOverlap(Map.DicRiverBed[ActivePiece.Shape], ActivePiece.GetWorld() * PartInverse) > NoSurface)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// CheckPlaceAlt: Height is over the ground, which may itself go up and down.
        /// </summary>
        public bool CheckHeight(VillagePart Part, float Height)
        {
            if ((Part.Number == VillagePart.Church || Part.Number == VillagePart.Windmill) && Height > MaximumTowerHeight)
            {
                return false;
            }

            return Height <= MaximumHeight;
        }

        /// <summary>
        /// GetePlaceParts at a place: the part with the highest top within Radius of it, but for the ground; null for none.
        /// </summary>
        public VillagePlacedPart GetPartAt(Vector3 Position, float Radius, out float Top)
        {
            VillagePlacedPart Highest = null;
            Top = 0f;
            Vector3[] ArrayCorner = { new Vector3(Radius, 0f, Radius), new Vector3(-Radius, 0f, -Radius), new Vector3(-Radius, 0f, Radius),
                new Vector3(Radius, 0f, Radius), new Vector3(Radius, 0f, -Radius), new Vector3(-Radius, 0f, -Radius) };
            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                if (ActivePart.Part.IsGround)
                {
                    continue;
                }

                Matrix PartInverse = Matrix.Invert(ActivePart.GetWorld());
                for (int T = 0; T < 2; ++T)
                {
                    float Lowest;
                    float TriangleTop;
                    float Surface = ActivePart.Part.Volume.GetTriangleOverlap(Vector3.Transform(Position + ArrayCorner[T * 3], PartInverse),
                        Vector3.Transform(Position + ArrayCorner[T * 3 + 1], PartInverse), Vector3.Transform(Position + ArrayCorner[T * 3 + 2], PartInverse), out Lowest,
                        out TriangleTop);
                    if (Surface > NoSurface && (Highest == null || TriangleTop + ActivePart.Position.Y > Top))
                    {
                        Highest = ActivePart;
                        Top = TriangleTop + ActivePart.Position.Y;
                    }
                }
            }

            return Highest;
        }

        /// <summary>
        /// MagnetParts: a part goes against the ones it snaps to, or on the one of its size under it. Whether it moved.
        /// </summary>
        public bool SnapPart(VillagePart Part, ref Vector3 Position, ref int Turn)
        {
            if (!Part.IsSnapped)
            {
                return false;
            }

            Matrix World = VillagePlacedPart.GetWorld(Position, Turn);
            Vector3 SnapMinimum = GetFlat(Part.SnapMinimum);
            Vector3 SnapMaximum = GetFlat(Part.SnapMaximum);
            Vector3 FirstEnd = GetFlat(Vector3.Transform(SnapMinimum, World));
            Vector3 SecondEnd = GetFlat(Vector3.Transform(SnapMaximum, World));
            float HalfLength = 0.5f * Vector3.Distance(SnapMaximum, SnapMinimum);
            float Surface = Part.Floors.GetSurface();
            List<VillagePlacedPart> ListNearPart = new List<VillagePlacedPart>();
            VillagePlacedPart Nearest = null;
            float NearestDistance = 0f;
            VillagePlacedPart StackPart = null;
            float StackedShare = 0f;
            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                VillagePart Other = ActivePart.Part;
                if (!Other.IsSnapTarget || Other.IsLine != Part.IsLine)
                {
                    continue;
                }

                Vector3 OtherMinimum = GetFlat(Other.SnapMinimum);
                Vector3 OtherMaximum = GetFlat(Other.SnapMaximum);
                Vector3 Offset = GetFlat(Position - ActivePart.Position);
                if (Offset.Length() > SnapDistance + 0.5f * Vector3.Distance(OtherMaximum, OtherMinimum) + HalfLength)
                {
                    continue;
                }

                if (!Part.IsLine && Math.Abs(Other.Footprint.GetSurface() - Surface) < SameSurface
                    && Math.Abs(ActivePart.Position.Y - Position.Y) <= 1f + Other.Height)
                {
                    float Share = Other.Floors.GetOverlap(Part.Footprint, World * Matrix.Invert(ActivePart.GetWorld())) / Surface;
                    if (Share > StackShare && (StackPart == null || Share > StackedShare))
                    {
                        StackPart = ActivePart;
                        StackedShare = Share;
                    }
                }

                if (ActivePart.Position.Y >= Position.Y + Part.Height || ActivePart.Position.Y + Other.Height <= Position.Y || ListNearPart.Count >= MaximumNearCount)
                {
                    continue;
                }

                float Distance;
                if (Part.IsLine)
                {
                    Matrix OtherWorld = ActivePart.GetWorld();
                    Vector3 OtherFirstEnd = GetFlat(Vector3.Transform(OtherMinimum, OtherWorld));
                    Vector3 OtherSecondEnd = GetFlat(Vector3.Transform(OtherMaximum, OtherWorld));
                    Distance = Math.Min(Vector3.Distance(OtherFirstEnd, SecondEnd), Vector3.Distance(OtherSecondEnd, FirstEnd));
                }
                else
                {
                    Distance = GetBoxDistance(Vector3.Transform(Offset, VillagePlacedPart.GetTurnMatrix(-ActivePart.Turn)), OtherMinimum, OtherMaximum);
                }

                ListNearPart.Add(ActivePart);
                if (Nearest == null || Distance < NearestDistance)
                {
                    Nearest = ActivePart;
                    NearestDistance = Distance;
                }
            }

            if (StackPart != null)
            {
                Turn = GetStackTurn(StackPart.Turn, Turn, SnapMinimum, SnapMaximum);
                Position.X = StackPart.Position.X;
                Position.Z = StackPart.Position.Z;
                return true;
            }

            if (Nearest == null)
            {
                return false;
            }

            Vector3 Shift = Vector3.Zero;
            bool IsMoved;
            if (Part.IsLine)
            {
                Matrix NearWorld = Nearest.GetWorld();
                Vector3 FirstGap = GetFlat(Vector3.Transform(GetFlat(Nearest.Part.SnapMaximum), NearWorld)) - FirstEnd;
                Vector3 SecondGap = GetFlat(Vector3.Transform(GetFlat(Nearest.Part.SnapMinimum), NearWorld)) - SecondEnd;
                Shift = SecondGap;
                if (FirstGap.Length() < SecondGap.Length())
                {
                    Shift = FirstGap;
                }

                IsMoved = true;
            }
            else
            {
                Turn = GetSquareTurn(Nearest.Turn, Turn);
                IsMoved = GetPush(ListNearPart, Position, Turn, SnapMinimum, SnapMaximum, out Shift);
            }

            if (IsMoved)
            {
                Position.X += (int)Shift.X;
                Position.Z += (int)Shift.Z;
            }

            return IsMoved;
        }

        private static Vector3 GetFlat(Vector3 Position)
        {
            return new Vector3(Position.X, 0f, Position.Z);
        }

        private static float GetBoxDistance(Vector3 Local, Vector3 BoxMinimum, Vector3 BoxMaximum)
        {
            float GapX = Math.Min(Math.Abs(Local.X - BoxMaximum.X), Math.Abs(BoxMinimum.X - Local.X));
            float GapZ = Math.Min(Math.Abs(Local.Z - BoxMaximum.Z), Math.Abs(BoxMinimum.Z - Local.Z));
            if (Local.X <= BoxMaximum.X && Local.X >= BoxMinimum.X)
            {
                return GapZ;
            }

            if (Local.Z <= BoxMaximum.Z && Local.Z >= BoxMinimum.Z)
            {
                return GapX;
            }

            return (float)Math.Sqrt(GapX * GapX + GapZ * GapZ);
        }

        /// <summary>
        /// On a part of its size, a long part lies as the one under it, one way or the other; a square one turns by quarters.
        /// </summary>
        private static int GetStackTurn(int BaseTurn, int Turn, Vector3 SnapMinimum, Vector3 SnapMaximum)
        {
            if (Math.Abs(SnapMaximum.X - SnapMinimum.X - (SnapMaximum.Z - SnapMinimum.Z)) <= 1f)
            {
                return GetSquareTurn(BaseTurn, Turn);
            }

            int Difference = VillagePlacedPart.LimitTurn(Turn - BaseTurn);
            if (Difference >= VillagePlacedPart.QuarterTurn && Difference < VillagePlacedPart.QuarterTurn * 3)
            {
                return VillagePlacedPart.LimitTurn(BaseTurn + VillagePlacedPart.QuarterTurn * 2);
            }

            return BaseTurn;
        }

        private static int GetSquareTurn(int BaseTurn, int Turn)
        {
            int Difference = VillagePlacedPart.LimitTurn(Turn - BaseTurn);
            if (Difference % VillagePlacedPart.QuarterTurn == 0)
            {
                return VillagePlacedPart.LimitTurn(Turn);
            }

            int QuarterCount = (Difference + VillagePlacedPart.QuarterTurn / 2) / VillagePlacedPart.QuarterTurn;
            return VillagePlacedPart.LimitTurn(BaseTurn + QuarterCount * VillagePlacedPart.QuarterTurn);
        }

        /// <summary>
        /// The shortest push on each axis that puts the part's sides against its neighbours'.
        /// </summary>
        private static bool GetPush(List<VillagePlacedPart> ListNearPart, Vector3 Position, int Turn, Vector3 SnapMinimum, Vector3 SnapMaximum, out Vector3 Shift)
        {
            Shift = Vector3.Zero;
            bool IsMoved = false;
            int ShiftTurn = 0;
            foreach (VillagePlacedPart ActivePart in ListNearPart)
            {
                int RelativeTurn = VillagePlacedPart.LimitTurn(Turn - ActivePart.Turn);
                if (RelativeTurn % VillagePlacedPart.QuarterTurn != 0)
                {
                    continue;
                }

                Vector3 Local = Vector3.Transform(Position - ActivePart.Position, VillagePlacedPart.GetTurnMatrix(-ActivePart.Turn));
                Matrix RelativeMatrix = VillagePlacedPart.GetTurnMatrix(RelativeTurn);
                Vector3 FirstCorner = Vector3.Transform(SnapMaximum, RelativeMatrix);
                Vector3 SecondCorner = Vector3.Transform(SnapMinimum, RelativeMatrix);
                Vector3 LocalMaximum = Vector3.Max(FirstCorner, SecondCorner) + Local;
                Vector3 LocalMinimum = Vector3.Min(FirstCorner, SecondCorner) + Local;
                Vector3 TargetMinimum = ActivePart.Part.SnapMinimum;
                Vector3 TargetMaximum = ActivePart.Part.SnapMaximum;
                Vector3 Push = Vector3.Zero;
                if (LocalMaximum.X > TargetMinimum.X && LocalMinimum.X < TargetMaximum.X)
                {
                    Push.Z = TargetMaximum.Z - LocalMinimum.Z;
                    if (LocalMaximum.Z <= TargetMinimum.Z)
                    {
                        Push.Z = TargetMinimum.Z - LocalMaximum.Z;
                    }
                }
                else if (LocalMaximum.Z > TargetMinimum.Z && LocalMinimum.Z < TargetMaximum.Z)
                {
                    Push.X = TargetMaximum.X - LocalMinimum.X;
                    if (LocalMaximum.X <= TargetMinimum.X)
                    {
                        Push.X = TargetMinimum.X - LocalMaximum.X;
                    }
                }

                if (Push.Length() > SnapDistance)
                {
                    continue;
                }

                if (!IsMoved)
                {
                    ShiftTurn = ActivePart.Turn;
                }

                IsMoved = true;
                Push = Vector3.Transform(Push, VillagePlacedPart.GetTurnMatrix(ActivePart.Turn - ShiftTurn));
                Shift.X = GetShorterPush(Shift.X, Push.X);
                Shift.Z = GetShorterPush(Shift.Z, Push.Z);
            }

            Shift = Vector3.Transform(Shift, VillagePlacedPart.GetTurnMatrix(ShiftTurn));
            return IsMoved;
        }

        private static float GetShorterPush(float Shift, float Push)
        {
            if (Shift == 0f || (Push != 0f && Math.Abs(Shift) > Math.Abs(Push)))
            {
                return Push;
            }

            return Shift;
        }

        /// <summary>
        /// CheckWallEditParts: a part at Across and Up of the middle of a house's wall: where it stands in the village, how it turns, and whether all of it
        /// lies on the wall with nothing in its way.
        /// </summary>
        public void CheckWallPart(VillagePart Part, VillagePlacedPart House, int WallNumber, float Across, float Up, VillagePlaceCheck Check, out Vector3 Position,
            out int Turn)
        {
            Check.Clear();
            VillageWall Wall = new VillageWall(House.Part.Walls, WallNumber);
            Vector3 Local = Vector3.Transform(new Vector3(Across, Up, 0f), Wall.GetBasis());
            Matrix HouseWorld = House.GetWorld();
            Vector3 WorldNormal = Vector3.TransformNormal(Wall.Normal, HouseWorld);
            Position = Vector3.Transform(Local, HouseWorld);
            Turn = VillagePlacedPart.GetTurn((float)Math.Atan2(WorldNormal.X, WorldNormal.Z));

            // The wall is laid down flat: its normal goes up, and up goes back.
            Matrix WallBasis = Matrix.Identity;
            WallBasis.Up = Wall.Normal;
            WallBasis.Backward = Vector3.Up;
            WallBasis.Right = Vector3.Cross(Wall.Normal, Vector3.Up);
            WallBasis.Translation = Local;
            Matrix WallMove = Matrix.Invert(WallBasis);
            float Surface = 0f;
            float WallSurface = 0f;
            for (int T = 0; T < Part.Footprint.TriangleCount; ++T)
            {
                Vector3 A = Part.Footprint.ListCorner[T * 3];
                Vector3 B = Part.Footprint.ListCorner[T * 3 + 1];
                Vector3 C = Part.Footprint.ListCorner[T * 3 + 2];
                Surface += 0.5f * Vector3.Cross(B - A, C - A).Length();
                WallSurface += House.Part.Walls.GetWallOverlap(GetLaidDown(A), GetLaidDown(B), GetLaidDown(C), WallMove);
            }

            Matrix World = VillagePlacedPart.GetWorld(Position, Turn);
            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                VillageArea OtherVolume = ActivePart.Part.Volume;
                float HeightOffset = Position.Y - ActivePart.Position.Y;
                if (ActivePart == House || Part.Volume.Maximum.Y == 0f || OtherVolume.Maximum.Y == 0f || Part.Volume.Maximum.Y + HeightOffset <= OtherVolume.Minimum.Y
                    || Part.Volume.Minimum.Y + HeightOffset >= OtherVolume.Maximum.Y)
                {
                    continue;
                }

                float Overlap = OtherVolume.GetOverlap(Part.Volume, World * Matrix.Invert(ActivePart.GetWorld()));
                if (Overlap >= NoSurface && Overlap / Surface > NoSurface)
                {
                    return;
                }
            }

            Check.ListBase.Add(House);
            Check.IsAllowed = WallSurface / Surface >= WallShare;
        }

        private static Vector3 GetLaidDown(Vector3 Position)
        {
            return new Vector3(Position.X, Position.Z, Position.Y);
        }
    }
}
