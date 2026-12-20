using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class StrideBudget
    {
        private readonly LifeSimMap Grid;
        // The map the positions of the move are in, and the zones of spells whose ground can be difficult terrain.
        private readonly MapInfo Frame;
        private readonly List<SpellZone> ListZone;
        private readonly bool RequiresClearTerrain;
        private readonly Vector3 Start;
        private bool LeftStartingTile;
        private float Remaining;
        private float IgnoredTerrainRemaining;

        internal StrideBudget(PlayerCharacter Character, MapInfo Area, List<SpellZone> ListZone)
            : this(Character, Area, ListZone, PracticeMath.StrideUnits(Character))
        {
        }

        // A Stride shorter than the character's Speed, such as the half Speed of a Sneak.
        internal StrideBudget(PlayerCharacter Character, MapInfo Area, List<SpellZone> ListZone, float Distance)
            : this(Area, Distance, false, Character.Position, ListZone)
        {
            IgnoredTerrainRemaining = PracticeMath.ToUnits(Math.Max(0, Character.Combat.GetIgnoredStrideTerrainFeet()));
        }

        internal StrideBudget(MapInfo Area, float Distance, bool RequiresClearTerrain, Vector3 Start, List<SpellZone> ListZone)
        {
            Frame = Area;
            this.ListZone = ListZone;
            Remaining = Distance;
            this.RequiresClearTerrain = RequiresClearTerrain;
            this.Start = Start;
            if (Area != null && Area.Kind == GroundKind.Grid && Area.MapMapContainer != null)
            {
                Grid = Area.MapMapContainer.ActiveMap;
            }
        }

        internal float Advance(Vector3 From, Vector3 To, bool Ground)
        {
            Vector3 Offset = To - From;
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

        // Off a grid, only the zones of spells make the ground difficult. The move is measured foot by foot while there are zones.
        private float AdvanceOffGrid(Vector3 From, Vector3 Offset, float Length)
        {
            if (ListZone.Count == 0)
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

        // The extra cost of moving on the ground at the point: the difficult terrain of the grid and of the zones of spells, the worst of them.
        private int GetExtraStrideCost(Vector3 Point)
        {
            int Surcharge = 0;
            if (Grid != null)
            {
                Surcharge = GridNavGeometry.GetExtraStrideCost(Grid, Point);
            }

            foreach (SpellZone ActiveZone in ListZone)
            {
                Surcharge = Math.Max(Surcharge, ActiveZone.GetExtraStrideCost(Point, Frame));
            }

            return Surcharge;
        }

        private bool CanEnter(Vector3 Point, int Surcharge)
        {
            if (HasLeftStartingSpace(Point))
            {
                LeftStartingTile = true;
            }
            return !LeftStartingTile || Surcharge == 0;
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
