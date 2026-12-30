using System;
using System.Collections.Generic;
using DotRecast.Core;
using DotRecast.Core.Numerics;
using DotRecast.Recast;
using DotRecast.Recast.Geom;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Cuts the ground a creature can walk on into the polygons paths are found on, in one tile. It takes the steps of RcBuilder, with three of its own. CutRegionsInSquares saves time. The two others are there because RcBuilder stops on ground
    /// that has a single cell of another kind or a gap of a single cell, or two floors that are joined one way only.
    /// </summary>
    public static class WalkableMeshBuilder
    {
        // The neighbors of a cell: one on each side.
        private const int SideCount = 4;
        // The side of the squares the ground is cut into, in cells.
        private const int SquareCells = 40;
        // The side a span has the gap on, and the sides to leave by, one after the other, to go around it and come back.
        private const int GapSide = 2;
        private static readonly int[] ArraySideAroundGap = new int[] { 1, 2, 2, 3, 3, 0, 0, 1 };

        public static RcBuilderResult Build(IRcInputGeomProvider Ground, RcConfig Config)
        {
            return Build(Ground, Config, Ground.GetMeshBoundsMin(), Ground.GetMeshBoundsMax(), 0, 0);
        }

        // One tile of a mesh whose first tile starts at BoundsMin.
        public static RcBuilderResult Build(IRcInputGeomProvider Ground, RcConfig Config, RcVec3f BoundsMin, RcVec3f BoundsMax, int TileX, int TileY)
        {
            RcContext Context = new RcContext();
            RcBuilderConfig TileConfig = new RcBuilderConfig(Config, BoundsMin, BoundsMax, TileX, TileY);
            RcHeightfield Solid = RcVoxelizations.BuildSolidHeightfield(Context, Ground, TileConfig);
            KeepWalkableSpans(Context, Solid, Config);
            RcCompactHeightfield Walkable = CreateWalkableField(Context, Ground, Solid, Config);

            KeepMutualConnections(Walkable);
            if (HasStories(Walkable))
            {
                RcRegions.BuildLayerRegions(Context, Walkable, Config.MinRegionArea);
            }
            else
            {
                RcRegions.BuildDistanceField(Context, Walkable);
                RcRegions.BuildRegions(Context, Walkable, Config.MinRegionArea, Config.MergeRegionArea);
            }

            JoinLoneSpans(Walkable);
            WidenLoneGaps(Walkable);
            CutRegionsInSquares(Walkable);

            RcContourSet Outlines = RcContours.BuildContours(Context, Walkable, Config.MaxSimplificationError, Config.MaxEdgeLen, (int)RcBuildContoursFlags.RC_CONTOUR_TESS_WALL_EDGES);
            RcPolyMesh Mesh = RcMeshs.BuildPolyMesh(Context, Outlines, Config.MaxVertsPerPoly);
            RcPolyMeshDetail Heights = RcMeshDetails.BuildPolyMeshDetail(Context, Mesh, Walkable, Config.DetailSampleDist, Config.DetailSampleMaxError);
            return new RcBuilderResult(TileX, TileY, Solid, Walkable, Outlines, Mesh, Heights, Context);
        }

        private static void KeepWalkableSpans(RcContext Context, RcHeightfield Solid, RcConfig Config)
        {
            if (Config.FilterLowHangingObstacles)
            {
                RcFilters.FilterLowHangingWalkableObstacles(Context, Config.WalkableClimb, Solid);
            }

            if (Config.FilterLedgeSpans)
            {
                RcFilters.FilterLedgeSpans(Context, Config.WalkableHeight, Config.WalkableClimb, Solid);
            }

            if (Config.FilterWalkableLowHeightSpans)
            {
                RcFilters.FilterWalkableLowHeightSpans(Context, Config.WalkableHeight, Solid);
            }
        }

        private static RcCompactHeightfield CreateWalkableField(RcContext Context, IRcInputGeomProvider Ground, RcHeightfield Solid, RcConfig Config)
        {
            RcCompactHeightfield Walkable = RcCompacts.BuildCompactHeightfield(Context, Config.WalkableHeight, Config.WalkableClimb, Solid);
            RcAreas.ErodeWalkableArea(Context, Config.WalkableRadius, Walkable);
            foreach (RcConvexVolume MarkedVolume in Ground.ConvexVolumes())
            {
                RcAreas.MarkConvexPolyArea(Context, MarkedVolume.verts, MarkedVolume.hmin, MarkedVolume.hmax, MarkedVolume.areaMod, Walkable);
            }

            return Walkable;
        }

        // Whether some ground lies over other ground, as the upper floor of a house over its hall. A region grown from the distance to the walls can climb the stairs and come
        // to lie over itself, and its outline then loses a part of the floor. The regions of the layers never do.
        private static bool HasStories(RcCompactHeightfield Walkable)
        {
            foreach (RcCompactCell Cell in Walkable.cells)
            {
                int WalkableCount = 0;
                for (int S = Cell.index; S < Cell.index + Cell.count; S++)
                {
                    if (Walkable.areas[S] != RcRecast.RC_NULL_AREA)
                    {
                        WalkableCount++;
                    }
                }

                if (WalkableCount > 1)
                {
                    return true;
                }
            }

            return false;
        }

        // Where floors are close, a span can lead to a neighbor that leads back to another floor. The outline of a region can't be walked over such a step.
        private static void KeepMutualConnections(RcCompactHeightfield Walkable)
        {
            for (int Y = 0; Y < Walkable.height; Y++)
            {
                for (int X = 0; X < Walkable.width; X++)
                {
                    RcCompactCell Cell = Walkable.cells[X + Y * Walkable.width];
                    for (int S = Cell.index; S < Cell.index + Cell.count; S++)
                    {
                        for (int D = 0; D < SideCount; D++)
                        {
                            int Neighbor = GetNeighbor(Walkable, X, Y, S, D);
                            if (Neighbor >= 0 && GetNeighbor(Walkable, X + RcRecast.GetDirOffsetX(D), Y + RcRecast.GetDirOffsetY(D), Neighbor, GetOppositeSide(D)) != S)
                            {
                                RcCompactSpanBuilder EditedSpan = RcCompactSpanBuilder.NewBuilder(ref Walkable.spans[S]);
                                RcRecast.SetCon(EditedSpan, D, RcRecast.RC_NOT_CONNECTED);
                                Walkable.spans[S] = EditedSpan.Build();
                            }
                        }
                    }
                }
            }
        }

        // A span alone inside a region, as a speck of road in the grass, becomes a part of it: the area of so small a hole is rounded to nothing, and it would pass for a second
        // outline of the region.
        private static void JoinLoneSpans(RcCompactHeightfield Walkable)
        {
            for (int Y = 0; Y < Walkable.height; Y++)
            {
                for (int X = 0; X < Walkable.width; X++)
                {
                    RcCompactCell Cell = Walkable.cells[X + Y * Walkable.width];
                    for (int S = Cell.index; S < Cell.index + Cell.count; S++)
                    {
                        int SurroundingSpan = GetSurroundingSpan(Walkable, X, Y, S);
                        if (SurroundingSpan >= 0)
                        {
                            Walkable.spans[S] = RcCompactSpanBuilder.NewBuilder(ref Walkable.spans[S]).WithReg(Walkable.spans[SurroundingSpan].reg).Build();
                            Walkable.areas[S] = Walkable.areas[SurroundingSpan];
                        }
                    }
                }
            }
        }

        // A gap of a single cell in a region, as a post leaves, is as small a hole. It takes the cell beside it too, which leaves the way around it open.
        private static void WidenLoneGaps(RcCompactHeightfield Walkable)
        {
            for (int Y = 0; Y < Walkable.height; Y++)
            {
                for (int X = 0; X < Walkable.width; X++)
                {
                    RcCompactCell Cell = Walkable.cells[X + Y * Walkable.width];
                    for (int S = Cell.index; S < Cell.index + Cell.count; S++)
                    {
                        if (IsInRegion(Walkable, S) && IsBesideLoneGap(Walkable, X, Y, S))
                        {
                            Walkable.spans[S] = RcCompactSpanBuilder.NewBuilder(ref Walkable.spans[S]).WithReg(0).Build();
                            Walkable.areas[S] = RcRecast.RC_NULL_AREA;
                        }
                    }
                }
            }
        }

        // RcMeshs joins the triangles of an outline two by two, and looks at every pair again each time. The outline around a street of fenced gardens has a thousand corners
        // and takes seconds. Regions no wider than a square keep every outline short, and the paths cross from one square to the next.
        private static void CutRegionsInSquares(RcCompactHeightfield Walkable)
        {
            int[] ArrayCutRegion = new int[Walkable.spanCount];
            Queue<RegionSpan> QueueOpenSpan = new Queue<RegionSpan>();
            int RegionCount = 0;
            for (int Y = 0; Y < Walkable.height; Y++)
            {
                for (int X = 0; X < Walkable.width; X++)
                {
                    RcCompactCell Cell = Walkable.cells[X + Y * Walkable.width];
                    for (int S = Cell.index; S < Cell.index + Cell.count; S++)
                    {
                        if (IsInRegion(Walkable, S) && ArrayCutRegion[S] == 0)
                        {
                            RegionCount++;
                            ArrayCutRegion[S] = RegionCount;
                            QueueOpenSpan.Enqueue(new RegionSpan(X, Y, S));
                            SpreadInSquare(Walkable, ArrayCutRegion, QueueOpenSpan);
                        }
                    }
                }
            }

            for (int S = 0; S < Walkable.spanCount; S++)
            {
                if (ArrayCutRegion[S] != 0)
                {
                    Walkable.spans[S] = RcCompactSpanBuilder.NewBuilder(ref Walkable.spans[S]).WithReg(ArrayCutRegion[S]).Build();
                }
            }

            Walkable.maxRegions = Math.Max(Walkable.maxRegions, RegionCount + 1);
        }

        // Gives the region of the waiting span to every span it leads to in the same square and the same region.
        private static void SpreadInSquare(RcCompactHeightfield Walkable, int[] ArrayCutRegion, Queue<RegionSpan> QueueOpenSpan)
        {
            while (QueueOpenSpan.Count > 0)
            {
                RegionSpan OpenSpan = QueueOpenSpan.Dequeue();
                for (int D = 0; D < SideCount; D++)
                {
                    int NextX = OpenSpan.X + RcRecast.GetDirOffsetX(D);
                    int NextY = OpenSpan.Y + RcRecast.GetDirOffsetY(D);
                    int Neighbor = GetNeighbor(Walkable, OpenSpan.X, OpenSpan.Y, OpenSpan.Span, D);
                    if (Neighbor >= 0 && ArrayCutRegion[Neighbor] == 0 && Walkable.spans[Neighbor].reg == Walkable.spans[OpenSpan.Span].reg
                        && NextX / SquareCells == OpenSpan.X / SquareCells && NextY / SquareCells == OpenSpan.Y / SquareCells)
                    {
                        ArrayCutRegion[Neighbor] = ArrayCutRegion[OpenSpan.Span];
                        QueueOpenSpan.Enqueue(new RegionSpan(NextX, NextY, Neighbor));
                    }
                }
            }
        }

        // True when the span leads nowhere by the side of the gap, and its region goes all the way around that cell.
        private static bool IsBesideLoneGap(RcCompactHeightfield Walkable, int X, int Y, int Span)
        {
            int GapSpan = GetNeighbor(Walkable, X, Y, Span, GapSide);
            if (GapSpan >= 0 && IsInRegion(Walkable, GapSpan))
            {
                return false;
            }

            int VisitedSpan = Span;
            foreach (int Side in ArraySideAroundGap)
            {
                int NextSpan = GetNeighbor(Walkable, X, Y, VisitedSpan, Side);
                if (NextSpan < 0 || Walkable.spans[NextSpan].reg != Walkable.spans[Span].reg)
                {
                    return false;
                }

                X += RcRecast.GetDirOffsetX(Side);
                Y += RcRecast.GetDirOffsetY(Side);
                VisitedSpan = NextSpan;
            }

            return VisitedSpan == Span;
        }

        // One of the spans around it when they are all of the same other region, or -1.
        private static int GetSurroundingSpan(RcCompactHeightfield Walkable, int X, int Y, int Span)
        {
            if (!IsInRegion(Walkable, Span))
            {
                return -1;
            }

            int SurroundingSpan = GetNeighbor(Walkable, X, Y, Span, 0);
            if (SurroundingSpan < 0 || !IsInRegion(Walkable, SurroundingSpan) || Walkable.spans[SurroundingSpan].reg == Walkable.spans[Span].reg)
            {
                return -1;
            }

            for (int D = 1; D < SideCount; D++)
            {
                int Neighbor = GetNeighbor(Walkable, X, Y, Span, D);
                if (Neighbor < 0 || Walkable.spans[Neighbor].reg != Walkable.spans[SurroundingSpan].reg)
                {
                    return -1;
                }
            }

            return SurroundingSpan;
        }

        private static bool IsInRegion(RcCompactHeightfield Walkable, int Span)
        {
            return Walkable.spans[Span].reg != 0 && (Walkable.spans[Span].reg & RcRecast.RC_BORDER_REG) == 0;
        }

        // The span a creature steps on when it leaves this one by that side, or -1.
        private static int GetNeighbor(RcCompactHeightfield Walkable, int X, int Y, int Span, int Side)
        {
            int Connection = RcRecast.GetCon(in Walkable.spans[Span], Side);
            if (Connection == RcRecast.RC_NOT_CONNECTED)
            {
                return -1;
            }

            return Walkable.cells[X + RcRecast.GetDirOffsetX(Side) + (Y + RcRecast.GetDirOffsetY(Side)) * Walkable.width].index + Connection;
        }

        private static int GetOppositeSide(int Side)
        {
            return (Side + SideCount / 2) % SideCount;
        }
    }
}
