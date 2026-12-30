using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class StrideBudget
    {
        // The extra feet per foot moved in difficult terrain. Greater difficult terrain costs more.
        private const int DifficultTerrainCost = 1;

        private readonly LifeSimMap Grid;
        private readonly PlayerCharacter Mover;
        // The map the positions of the move are in, and the zones of spells whose ground can be difficult terrain.
        private readonly MapInfo Frame;
        private readonly List<SpellZone> ListZone;
        // The zones entering or leaving which costs more movement, as a trench, and those of them the move is in.
        private readonly List<SpellZone> ListEdgedZone;
        private readonly List<SpellZone> ListEnteredZone;
        // The zones the mover can't move into, and those of them it is in, which it can leave.
        private readonly List<SpellZone> ListBarringZone;
        private readonly List<SpellZone> ListLeavableZone;
        // What keeps the mover from going farther from something, as a chain.
        private readonly List<CreatureLeash> ListLeash;
        // The way the stretch of the path being measured goes, which a current can go against.
        private Vector3 MeasuredWay;
        // The extra feet per foot moved that difficult terrain doesn't cost the mover (IgnoredTerrain).
        private readonly int IgnoredMoveCost;
        // Those the ground of the world alone doesn't cost it, in the terrain it favors.
        private readonly int IgnoredGroundCost;
        // How much farther than a Medium creature the mover reaches into a zone (SpellDamageArea.GetLargerSpaceUnits).
        private readonly float LargerSpaceUnits;
        private readonly bool RequiresClearTerrain;
        // The creatures whose space is difficult terrain for the move, as it tumbles through one of them.
        private readonly List<PlayerCharacter> ListHinderingCreature;
        private readonly Vector3 Start;
        private bool LeftStartingTile;
        private readonly float Distance;
        private float Remaining;
        private float IgnoredTerrainRemaining;

        internal StrideBudget(PlayerCharacter Character, MapInfo Area, List<SpellZone> ListZone)
            : this(Character, Area, ListZone, PracticeMath.StrideUnits(Character))
        {
        }

        // A Stride shorter than the character's Speed, such as the half Speed of a Sneak.
        internal StrideBudget(PlayerCharacter Character, MapInfo Area, List<SpellZone> ListZone, float Distance)
            : this(Character, Area, ListZone, Distance, Character.Position)
        {
        }

        // A Stride measured from where it started, once the character is on its way.
        internal StrideBudget(PlayerCharacter Character, MapInfo Area, List<SpellZone> ListZone, float Distance, Vector3 Start)
            : this(Character, Area, Distance, false, Start, ListZone)
        {
            IgnoredTerrainRemaining = PracticeMath.ToUnits(Math.Max(0, Character.Combat.GetIgnoredStrideTerrainFeet()));
        }

        internal StrideBudget(PlayerCharacter Mover, MapInfo Area, float Distance, bool RequiresClearTerrain, Vector3 Start, List<SpellZone> ListZone)
        {
            this.Mover = Mover;
            Frame = Area;
            this.ListZone = ListZone;
            this.Distance = Distance;
            Remaining = Distance;
            IgnoredMoveCost = IgnoredTerrain.GetMoveCost(Mover);
            IgnoredGroundCost = Mover.Combat.WildSkills.GetIgnoredMoveCost();
            LargerSpaceUnits = SpellDamageArea.GetLargerSpaceUnits(Mover);
            this.RequiresClearTerrain = RequiresClearTerrain;
            this.Start = Start;
            ListHinderingCreature = SpaceCrossing.GetHinderingCreatures(Mover);
            ListEdgedZone = new List<SpellZone>();
            ListEnteredZone = new List<SpellZone>();
            ListBarringZone = new List<SpellZone>();
            ListLeavableZone = new List<SpellZone>();
            ListLeash = CreatureLeashes.GetStoppingLeashes(Mover);
            foreach (SpellZone ActiveZone in ListZone)
            {
                if (ActiveZone.Bars(Mover))
                {
                    ListBarringZone.Add(ActiveZone);
                    if (ActiveZone.ContainsSpaceAt(Start, Area, LargerSpaceUnits))
                    {
                        ListLeavableZone.Add(ActiveZone);
                    }
                }

                if (ActiveZone.Edge != null)
                {
                    ListEdgedZone.Add(ActiveZone);
                    if (ActiveZone.ContainsPoint(Start, Area))
                    {
                        ListEnteredZone.Add(ActiveZone);
                    }
                }
            }

            if (Area != null && Area.Kind == GroundKind.Grid && Area.MapMapContainer != null)
            {
                Grid = Area.MapMapContainer.ActiveMap;
            }
        }

        // What the paths measured so far cost, with what the terrain adds.
        public float GetSpentUnits()
        {
            return Distance - Remaining;
        }

        internal float Advance(Vector3 From, Vector3 To, bool Ground)
        {
            Vector3 Offset = To - From;
            MeasuredWay = Offset;
            float Length = Offset.Length();
            if (!Ground)
            {
                if (Length > Remaining)
                {
                    return 0f;
                }
                return Spend(Length, 0);
            }

            if (Length <= .001f)
            {
                return Spend(Length, 0);
            }

            if (Grid == null)
            {
                return AdvanceOffGrid(From, Offset, Length);
            }

            float NextX = FirstBoundary(From.X, Offset.X, Grid.TileSize.X);
            float NextY = FirstBoundary(From.Y, Offset.Y, Grid.TileSize.Y);
            float StepX = BoundaryStep(Offset.X, Grid.TileSize.X);
            float StepY = BoundaryStep(Offset.Y, Grid.TileSize.Y);
            float Progress = 0f;
            float Travel = 0f;
            while (Progress < 1f && Remaining > .001f)
            {
                float End = Math.Min(1f, Math.Min(NextX, NextY));
                float Distance = (End - Progress) * Length;
                Vector3 Center = From + Offset * ((End + Progress) * .5f);
                int Surcharge = GetExtraStrideCost(Center);
                if (RequiresClearTerrain)
                {
                    if (!CanEnter(Center, Surcharge))
                    {
                        break;
                    }
                    Surcharge = 0;
                }

                if (IsBarredAt(Center) || !CrossEdges(Center))
                {
                    break;
                }

                float Allowed = Spend(Distance, Surcharge);
                Travel += Allowed;
                if (Allowed < Distance)
                {
                    break;
                }

                Progress = End;
                if (NextX <= End)
                {
                    NextX += StepX;
                }
                if (NextY <= End)
                {
                    NextY += StepY;
                }
            }
            return Travel;
        }

        // Off a grid, only spells make the ground difficult. The move is measured foot by foot while there are zones, or while every ground is difficult for the mover.
        private float AdvanceOffGrid(Vector3 From, Vector3 Offset, float Length)
        {
            if (ListZone.Count == 0 && ListLeash.Count == 0 && ListHinderingCreature.Count == 0 && !Mover.Combat.HasFlag(ConditionRules.DifficultGroundFlag))
            {
                return Spend(Length, 0);
            }

            float Piece = PracticeMath.ToUnits(1f);
            float Progress = 0f;
            float Travel = 0f;
            while (Progress < Length && Remaining > .001f)
            {
                float Distance = Math.Min(Piece, Length - Progress);
                Vector3 Center = From + Offset * ((Progress + Distance * .5f) / Length);
                int Surcharge = GetExtraStrideCost(Center);
                if (RequiresClearTerrain)
                {
                    if (!CanEnter(Center, Surcharge))
                    {
                        break;
                    }
                    Surcharge = 0;
                }

                if (IsBarredAt(Center) || !CrossEdges(Center))
                {
                    break;
                }

                float Allowed = Spend(Distance, Surcharge);
                Travel += Allowed;
                if (Allowed < Distance)
                {
                    break;
                }

                Progress += Distance;
            }
            return Travel;
        }

        internal bool CanEndStep(Vector3 Point)
        {
            return !RequiresClearTerrain || CanEnter(Point, GetExtraStrideCost(Point));
        }

        // The extra cost of moving on the ground at the point: the difficult terrain of the grid, of the zones of spells and of the mover's own condition, the worst of
        // them, less what the mover ignores.
        private int GetExtraStrideCost(Vector3 Point)
        {
            int Surcharge = 0;
            if (Mover.Combat.HasFlag(ConditionRules.DifficultGroundFlag))
            {
                Surcharge = 1;
            }

            List<SpellZoneLeveling> ListLeveling = GetLevelingAt(Point);
            if (Grid != null && ListLeveling.Count == 0)
            {
                Surcharge = Math.Max(Surcharge, GridNavGeometry.GetExtraStrideCost(Grid, Point) - IgnoredGroundCost);
            }

            int WorseningCost = 0;
            foreach (SpellZone ActiveZone in ListZone)
            {
                if (ActiveZone.SlowsMovement() && !IsLeveled(ListLeveling, ActiveZone.SourceSpell))
                {
                    int ZoneCost = Math.Max(ActiveZone.GetExtraMoveCost(Mover, false, Point, Frame), ActiveZone.GetCurrentCost(Mover, MeasuredWay, Point, Frame));
                    if (ActiveZone.WorsensTerrain)
                    {
                        WorseningCost = Math.Max(WorseningCost, ZoneCost);
                    }
                    else
                    {
                        Surcharge = Math.Max(Surcharge, ZoneCost);
                    }
                }
            }

            // Greater difficult terrain costs two more feet per foot at most.
            Surcharge = Math.Max(Surcharge, Math.Min(2, Surcharge + WorseningCost));

            foreach (PlayerCharacter HinderingCreature in ListHinderingCreature)
            {
                Vector3 Offset = CombatFrame.PositionIn(HinderingCreature, Frame) - Point;
                if (new Vector2(Offset.X, Offset.Y).Length() < HinderingCreature.CreatureSize.GetSpaceRadiusUnits())
                {
                    Surcharge = Math.Max(Surcharge, 1);
                }
            }

            return Math.Max(0, Surcharge - IgnoredMoveCost);
        }

        // True when difficult terrain slows the mover on the ground at the point.
        public bool IsSlowedAt(Vector3 Point)
        {
            return GetExtraStrideCost(Point) > 0;
        }

        // What evens out the ground at the point.
        private List<SpellZoneLeveling> GetLevelingAt(Vector3 Point)
        {
            List<SpellZoneLeveling> ListLeveling = new List<SpellZoneLeveling>();
            foreach (SpellZone ActiveZone in ListZone)
            {
                if (ActiveZone.Leveling != null && ActiveZone.ContainsPoint(Point, Frame))
                {
                    ListLeveling.Add(ActiveZone.Leveling);
                }
            }

            return ListLeveling;
        }

        private static bool IsLeveled(List<SpellZoneLeveling> ListLeveling, ActiveSpell TerrainSpell)
        {
            foreach (SpellZoneLeveling GroundLeveling in ListLeveling)
            {
                if (GroundLeveling.Levels(TerrainSpell))
                {
                    return true;
                }
            }

            return false;
        }

        // True when the point is in a zone the mover can't move into, or out of what holds it. It can still leave a zone it is in.
        private bool IsBarredAt(Vector3 Point)
        {
            foreach (CreatureLeash ActiveLeash in ListLeash)
            {
                if (ActiveLeash.Stops(Start, Point, Frame))
                {
                    return true;
                }
            }

            foreach (SpellZone BarringZone in ListBarringZone)
            {
                if (!BarringZone.ContainsSpaceAt(Point, Frame, LargerSpaceUnits))
                {
                    ListLeavableZone.Remove(BarringZone);
                }
                else if (!ListLeavableZone.Contains(BarringZone) || BarringZone.RepelsFrom(Mover, Start, Point, Frame))
                {
                    return true;
                }
            }

            return false;
        }

        // Spends the movement that the edges of zones between the last point and this one cost, as climbing into a trench or out of it. False when too little is left.
        private bool CrossEdges(Vector3 Point)
        {
            foreach (SpellZone EdgedZone in ListEdgedZone)
            {
                bool IsInside = EdgedZone.ContainsPoint(Point, Frame);
                if (IsInside == ListEnteredZone.Contains(EdgedZone))
                {
                    continue;
                }

                float CrossingUnits = PracticeMath.ToUnits(EdgedZone.Edge.CrossingFeet);
                if (CrossingUnits > Remaining)
                {
                    return false;
                }

                Remaining -= CrossingUnits;
                if (IsInside)
                {
                    ListEnteredZone.Add(EdgedZone);
                }
                else
                {
                    ListEnteredZone.Remove(EdgedZone);
                }
            }

            return true;
        }

        // The stretches of the path the move covers, the last one cut where its distance runs out.
        public List<PathSegment> GetCoveredSegments(List<PathSegment> ListPlannedSegment)
        {
            List<PathSegment> ListSegment = new List<PathSegment>();
            foreach (PathSegment PlannedSegment in ListPlannedSegment)
            {
                if (PlannedSegment.Polyline == null || PlannedSegment.Polyline.Count < 2)
                {
                    break;
                }

                bool Ground = PlannedSegment.Kind == Traversal.Walk || PlannedSegment.Kind == Traversal.Run;
                PathSegment Clipped = new PathSegment();
                Clipped.Kind = PlannedSegment.Kind;
                Clipped.RequiredPose = PlannedSegment.RequiredPose;
                Clipped.Surface = PlannedSegment.Surface;
                Clipped.Polyline.Add(PlannedSegment.Polyline[0]);
                for (int P = 1; P < PlannedSegment.Polyline.Count; P++)
                {
                    Vector3 From = PlannedSegment.Polyline[P - 1];
                    Vector3 To = PlannedSegment.Polyline[P];
                    float Length = Vector3.Distance(From, To);
                    if (Length <= .001f)
                    {
                        continue;
                    }

                    float Allowed = Advance(From, To, Ground);
                    if (Allowed < Length - .001f)
                    {
                        if (Allowed > .001f)
                        {
                            Clipped.Polyline.Add(Vector3.Lerp(From, To, Allowed / Length));
                        }

                        if (Clipped.Polyline.Count > 1)
                        {
                            ListSegment.Add(Clipped);
                        }

                        return ListSegment;
                    }

                    Clipped.Polyline.Add(To);
                }

                if (Clipped.Polyline.Count > 1)
                {
                    ListSegment.Add(Clipped);
                }
            }

            return ListSegment;
        }

        private bool CanEnter(Vector3 Point, int Surcharge)
        {
            if (HasLeftStartingSpace(Point))
            {
                LeftStartingTile = true;
            }
            return !LeftStartingTile || Surcharge == 0 || (Surcharge == DifficultTerrainCost && Mover.Combat.StepsIntoDifficultTerrain);
        }

        // Off a grid, the starting space is the 5-foot space around the start.
        private bool HasLeftStartingSpace(Vector3 Point)
        {
            if (Grid == null)
            {
                return Vector3.Distance(Point, Start) > PracticeMath.ToUnits(2.5f);
            }

            return MathF.Floor(Point.X / Grid.TileSize.X) != MathF.Floor(Start.X / Grid.TileSize.X) || MathF.Floor(Point.Y / Grid.TileSize.Y) != MathF.Floor(Start.Y / Grid.TileSize.Y);
        }

        private float Spend(float Distance, int Surcharge)
        {
            float Ignored = 0f;
            if (Surcharge > 0 && IgnoredTerrainRemaining > 0f)
            {
                // Ignoring ordinary difficult terrain reduces greater difficult terrain by one tier.
                Ignored = Math.Min(Distance, Math.Min(IgnoredTerrainRemaining, Remaining / Surcharge));
                IgnoredTerrainRemaining -= Ignored;
                Remaining = Math.Max(0f, Remaining - Ignored * Surcharge);
            }

            int Cost = 1 + Surcharge;
            float Charged = Math.Min(Distance - Ignored, Remaining / Cost);
            Remaining = Math.Max(0f, Remaining - Charged * Cost);
            return Ignored + Charged;
        }

        private static float FirstBoundary(float Start, float Delta, int TileSize)
        {
            if (Delta > 0f)
            {
                return ((MathF.Floor(Start / TileSize) + 1f) * TileSize - Start) / Delta;
            }
            if (Delta < 0f)
            {
                return ((MathF.Ceiling(Start / TileSize) - 1f) * TileSize - Start) / Delta;
            }
            return float.PositiveInfinity;
        }

        private static float BoundaryStep(float Delta, int TileSize)
        {
            if (Delta == 0f)
            {
                return float.PositiveInfinity;
            }
            return TileSize / Math.Abs(Delta);
        }
    }
}
