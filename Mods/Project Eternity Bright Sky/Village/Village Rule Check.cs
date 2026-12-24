using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Tells which rules a village keeps as it stands (AnalyzeSharlot, AnalyzeStera and the others): one is made each time the village is looked at.
    /// </summary>
    public class VillageRuleCheck
    {
        private const int RiverPartCount = 3;
        private const int FirstRiverPart = 2;

        private readonly VillageMap Map;
        private readonly StoryEventPlayer StoryEvents;
        private readonly int CulturePoint;

        /// <summary>
        /// What the rules of a garden count from: the part that stands near the middle of the ground, or that middle.
        /// </summary>
        private Vector3 Middle;

        public VillageRuleCheck(VillageMap Map, StoryEventPlayer StoryEvents, int CulturePoint, List<VillageCondition> ListCondition)
        {
            this.Map = Map;
            this.StoryEvents = StoryEvents;
            this.CulturePoint = CulturePoint;
            Middle = Vector3.Zero;
            foreach (VillageCondition ActiveCondition in ListCondition)
            {
                if (ActiveCondition.Rule.Kind == VillageRule.Kinds.GardenMiddle && IsKept(ActiveCondition.Rule))
                {
                    Middle = Map.GetPlacedParts(ActiveCondition.Rule.ArrayValue[0])[0].Position;
                }
            }
        }

        /// <summary>
        /// Whether the village keeps a rule. The one about its requests is not known here.
        /// </summary>
        public bool IsKept(VillageRule Rule)
        {
            int[] ArrayValue = Rule.ArrayValue;
            switch (Rule.Kind)
            {
                case VillageRule.Kinds.CulturePoints:
                    return CulturePoint >= ArrayValue[0];

                case VillageRule.Kinds.StoryFlag:
                    return StoryEvents.GetFlag(ArrayValue[0]) != 0;

                case VillageRule.Kinds.Parts:
                    return Map.GetPlacedCount(ArrayValue[1]) + Map.GetPlacedCount(ArrayValue[2]) + Map.GetPlacedCount(ArrayValue[3]) >= ArrayValue[0];

                case VillageRule.Kinds.PartType:
                    return VillageAnalysis.CountType(Map.ListPlacedPart, ArrayValue[1]) >= ArrayValue[0];

                case VillageRule.Kinds.Houses:
                    return CountHouses(ArrayValue) >= ArrayValue[0];

                case VillageRule.Kinds.LevelGrounds:
                    return Map.Balance != null && Map.Balance.IsLevel;

                case VillageRule.Kinds.PartBetween:
                    return IsBetween(ArrayValue);

                case VillageRule.Kinds.RiverNearParts:
                    return CountRiverNearParts(ArrayValue) >= ArrayValue[0];

                case VillageRule.Kinds.PartOnPart:
                    return IsPartOnPart(ArrayValue[0], ArrayValue[1]);

                case VillageRule.Kinds.TypeAroundPart:
                    List<VillagePlacedPart> ListCenter = Map.GetPlacedParts(ArrayValue[2]);
                    return ListCenter.Count > 0 && VillageAnalysis.CountType(Map.GetTerritoryParts(ListCenter[0]), ArrayValue[1]) >= ArrayValue[0];

                case VillageRule.Kinds.GardenMiddle:
                    List<VillagePlacedPart> ListMiddle = Map.GetPlacedParts(ArrayValue[0]);
                    return ListMiddle.Count > 0 && ListMiddle[0].Position.Length() < ArrayValue[1];

                case VillageRule.Kinds.GardenColumns:
                case VillageRule.Kinds.GardenRow:
                case VillageRule.Kinds.GardenCorner:
                case VillageRule.Kinds.PartsByRiver:
                    return CountGardenParts(Rule) >= ArrayValue[0];

                case VillageRule.Kinds.GardenSides:
                    return IsOnBothSides(ArrayValue);

                default:
                    return false;
            }
        }

        private int CountHouses(int[] ArrayValue)
        {
            int HouseCount = 0;
            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                if (ActivePart.Part.IsHouse && IsWantedHouse(ActivePart, ArrayValue))
                {
                    ++HouseCount;
                }
            }

            return HouseCount;
        }

        private bool IsWantedHouse(VillagePlacedPart House, int[] ArrayValue)
        {
            if (ArrayValue[1] != 0 && House.Part.Number != ArrayValue[1])
            {
                return false;
            }

            if (!IsPaintWorn(House, (VillageRule.HousePaints)ArrayValue[2]))
            {
                return false;
            }

            if (ArrayValue[3] == VillageRule.Anyone && House.Resident == VillagePlacedPart.NoResident)
            {
                return false;
            }

            if (ArrayValue[3] > VillageRule.Anyone && House.Resident != ArrayValue[3])
            {
                return false;
            }

            if (ArrayValue[4] != 0 && House.Position.Y < ArrayValue[4])
            {
                return false;
            }

            List<VillagePlacedPart> ListOn = Map.GetChildParts(House);
            return (ArrayValue[5] == 0 || CountPart(ListOn, ArrayValue[5]) > 0)
                && (ArrayValue[6] == 0 || VillageAnalysis.CountType(ListOn, ArrayValue[6]) > 0)
                && (ArrayValue[7] == 0 || CountPart(Map.GetTerritoryParts(House), ArrayValue[7]) > 0);
        }

        /// <summary>
        /// A house with two paints is known by its second.
        /// </summary>
        private static bool IsPaintWorn(VillagePlacedPart House, VillageRule.HousePaints WantedPaint)
        {
            if (WantedPaint == VillageRule.HousePaints.Any)
            {
                return true;
            }

            if (House.Part.PaintCount == 0)
            {
                return false;
            }

            int Paint = House.ArrayPaint[Math.Min(1, House.Part.PaintCount - 1)];
            if (WantedPaint == VillageRule.HousePaints.NotBlueGreenPurple)
            {
                return Paint != VillagePlacedPart.NoPaint && Paint != (int)VillageRule.HousePaints.Blue && Paint != (int)VillageRule.HousePaints.Green
                    && Paint != (int)VillageRule.HousePaints.Purple;
            }

            return Paint == (int)WantedPaint;
        }

        public static int CountPart(List<VillagePlacedPart> ListPlacedPart, int PartNumber)
        {
            int PartCount = 0;
            foreach (VillagePlacedPart ActivePart in ListPlacedPart)
            {
                if (ActivePart.Part.Number == PartNumber)
                {
                    ++PartCount;
                }
            }

            return PartCount;
        }

        private bool IsBetween(int[] ArrayValue)
        {
            List<VillagePlacedPart> ListBetween = Map.GetPlacedParts(ArrayValue[0]);
            List<VillagePlacedPart> ListFirst = Map.GetPlacedParts(ArrayValue[1]);
            List<VillagePlacedPart> ListSecond = Map.GetPlacedParts(ArrayValue[2]);
            if (ListBetween.Count == 0 || ListFirst.Count == 0 || ListSecond.Count == 0)
            {
                return false;
            }

            Vector2 First = GetFlat(ListFirst[0].Position);
            Vector2 ToSecond = GetFlat(ListSecond[0].Position) - First;
            Vector2 ToBetween = GetFlat(ListBetween[0].Position) - First;
            float Length = ToSecond.Length();
            if (Length > ArrayValue[3])
            {
                return false;
            }

            ToSecond /= Length;
            float Along = Vector2.Dot(ToSecond, ToBetween);
            return Along >= 0f && Along < Length && (ToBetween - ToSecond * Along).Length() <= ArrayValue[4];
        }

        private static Vector2 GetFlat(Vector3 Position)
        {
            return new Vector2(Position.X, Position.Z);
        }

        private int CountRiverNearParts(int[] ArrayValue)
        {
            int CellCount = 0;
            for (int P = 0; P < RiverPartCount; ++P)
            {
                List<VillagePlacedPart> ListPart = Map.GetPlacedParts(ArrayValue[FirstRiverPart + P * 2]);
                if (ListPart.Count > 0)
                {
                    CellCount += Math.Min(ArrayValue[FirstRiverPart + P * 2 + 1], Map.River.GetCellCount(ListPart[0].Position, ArrayValue[1]));
                }
            }

            return CellCount;
        }

        private bool IsPartOnPart(int PartNumber, int BaseNumber)
        {
            foreach (VillagePlacedPart ActiveBase in Map.GetPlacedParts(BaseNumber))
            {
                if (CountPart(Map.GetChildParts(ActiveBase), PartNumber) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private int CountGardenParts(VillageRule Rule)
        {
            int PartCount = 0;
            foreach (VillagePlacedPart ActivePart in Map.GetPlacedParts(Rule.ArrayValue[1]))
            {
                if (IsWellPlaced(ActivePart.Position, Rule))
                {
                    ++PartCount;
                }
            }

            return PartCount;
        }

        /// <summary>
        /// The X axis goes east and the Z axis goes south.
        /// </summary>
        private bool IsWellPlaced(Vector3 Position, VillageRule Rule)
        {
            Vector3 Offset = Position - Middle;
            switch (Rule.Kind)
            {
                case VillageRule.Kinds.GardenColumns:
                    return Math.Abs(Offset.X) >= Rule.ArrayValue[2] && Math.Abs(Offset.X) <= Rule.ArrayValue[3];

                case VillageRule.Kinds.GardenRow:
                    return Math.Abs(Offset.Z) < Rule.ArrayValue[2];

                case VillageRule.Kinds.PartsByRiver:
                    return Map.River.GetCellCount(Position, Rule.ArrayValue[2]) > 0;

                default:
                    VillageRule.GardenCorners Corner = (VillageRule.GardenCorners)Rule.ArrayValue[2];
                    if (Corner == VillageRule.GardenCorners.NorthWest || Corner == VillageRule.GardenCorners.SouthWest)
                    {
                        Offset.X = -Offset.X;
                    }

                    if (Corner == VillageRule.GardenCorners.NorthWest || Corner == VillageRule.GardenCorners.NorthEast)
                    {
                        Offset.Z = -Offset.Z;
                    }

                    return Offset.X >= Rule.ArrayValue[3] && Offset.Z >= Rule.ArrayValue[3];
            }
        }

        private bool IsOnBothSides(int[] ArrayValue)
        {
            bool HasWest = false;
            bool HasEast = false;
            foreach (VillagePlacedPart ActivePart in Map.GetPlacedParts(ArrayValue[0]))
            {
                Vector3 Offset = ActivePart.Position - Middle;
                if (Math.Abs(Offset.Z) <= ArrayValue[1])
                {
                    HasWest = HasWest || Offset.X < -ArrayValue[2];
                    HasEast = HasEast || Offset.X > ArrayValue[2];
                }
            }

            return HasWest && HasEast;
        }
    }
}
