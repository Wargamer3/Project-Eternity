using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where characters walk near the focus. Inside buildings: the walkable cells of the shown floor from the interior survey, with its
    // doors, stairs and ladders. Outdoors on the ground floor: the triangles the path search walks over, coloured by their kind, with
    // the blockers it steers around and its climb links.
    static class WalkOverlay
    {
        const int MaximumTriangles = 6000;

        public static void Build(OverlayArea Area, OverlaySketch Sketch, List<string> ListLegend, SceneDiagnostics Diagnostics)
        {
            int Cells = 0;
            int Links = 0;
            foreach (Structure NearHouse in Area.ListHouses)
            {
                InteriorSurvey Survey = Diagnostics.GetSurvey(NearHouse);
                Vector3 Origin = OverlayArea.GetHouseOrigin(NearHouse);
                if (Area.Floor < Survey.ListStoreys.Count)
                {
                    InteriorStorey Storey = Survey.ListStoreys[Area.Floor];
                    for (int C = 0; C < Storey.ArrayWalkable.Length; C++)
                    {
                        if (!Storey.ArrayWalkable[C])
                        {
                            continue;
                        }
                        Vector2 Center = Survey.GetCellCenter(C);
                        Vector3 Point = Origin + new Vector3(Center.X, Storey.Surface + 1f, Center.Y);
                        if (Area.IsNear(Point))
                        {
                            Sketch.AddDot(Point, Color.LightGreen);
                            Cells++;
                        }
                    }
                }
                foreach (InteriorLink ActiveLink in Survey.ListLinks)
                {
                    Vector3 First = Origin + new Vector3(ActiveLink.FirstPoint.X, ActiveLink.FirstPoint.Z + 2f, ActiveLink.FirstPoint.Y);
                    Vector3 Second = Origin + new Vector3(ActiveLink.SecondPoint.X, ActiveLink.SecondPoint.Z + 2f, ActiveLink.SecondPoint.Y);
                    Color Tint = GetLinkColor(ActiveLink);
                    Sketch.AddSegment(First, Second, Tint);
                    if (ActiveLink.IsBlocked())
                    {
                        Sketch.AddLabel((First + Second) * .5f, "Blocked " + ActiveLink.Kind.ToString().ToLowerInvariant(), Color.Red);
                    }
                    Links++;
                }
            }
            int Triangles = 0;
            if (!Area.OnlyFloor || Area.Floor == 0)
            {
                foreach (MapInfo NearChunk in Area.ListChunks)
                {
                    Triangles += AddGround(Area, Sketch, NearChunk, MaximumTriangles - Triangles);
                }
            }
            ListLegend.Add(Cells + " walkable cells, " + Links + " links in buildings");
            ListLegend.Add(Triangles + " ground triangles within 32 m");
            ListLegend.Add("Cyan door, magenta stairs, orange ladder, red blocked.");
            ListLegend.Add("Ground: green flat, yellow slope, tan road, blue water.");
        }

        static Color GetLinkColor(InteriorLink Link)
        {
            if (Link.IsBlocked())
            {
                return Color.Red;
            }
            switch (Link.Kind)
            {
                case InteriorLink.Kinds.Stairs:
                    return Color.Magenta;

                case InteriorLink.Kinds.Ladder:
                    return Color.Orange;

                default:
                    return Color.Cyan;
            }
        }

        static int AddGround(OverlayArea Area, OverlaySketch Sketch, MapInfo Chunk, int Room)
        {
            Vector3 Corner = ChunkOrigin.Shift(Chunk);
            float Reach = OverlayArea.Reach;
            NavSourceGeometry Source = LocalPathQuery.GetWalkSource(Chunk, Area.Focus.X - Corner.X - Reach, Area.Focus.Z - Corner.Z - Reach,
                Area.Focus.X - Corner.X + Reach, Area.Focus.Z - Corner.Z + Reach);
            int Added = 0;
            foreach (NavTriangle Walked in Source.Triangles)
            {
                if (Added >= Room)
                {
                    break;
                }
                Vector3 A = Corner + new Vector3(Walked.A.X, Walked.A.Z + 1f, Walked.A.Y);
                Vector3 B = Corner + new Vector3(Walked.B.X, Walked.B.Z + 1f, Walked.B.Y);
                Vector3 C = Corner + new Vector3(Walked.C.X, Walked.C.Z + 1f, Walked.C.Y);
                if (!Area.IsNear((A + B + C) / 3f))
                {
                    continue;
                }
                Color Tint = GetAreaColor(Walked.Area);
                Sketch.AddSegment(A, B, Tint);
                Sketch.AddSegment(B, C, Tint);
                Sketch.AddSegment(C, A, Tint);
                Added++;
            }
            foreach (BoxVolume Blocker in Source.Blockers)
            {
                if (Blocker.Floor == 0 && Area.IsNear(Corner + new Vector3(Blocker.Position.X, 0f, Blocker.Position.Y)))
                {
                    Sketch.AddBox(Blocker, Corner, Color.IndianRed);
                }
            }
            foreach (NavOffMeshLink Climb in Source.Links)
            {
                Vector3 Start = Corner + new Vector3(Climb.Start.X, Climb.Start.Z + 2f, Climb.Start.Y);
                Vector3 End = Corner + new Vector3(Climb.End.X, Climb.End.Z + 2f, Climb.End.Y);
                if (Area.IsNear(Start))
                {
                    Sketch.AddSegment(Start, End, Color.Cyan);
                }
            }
            return Added;
        }

        static Color GetAreaColor(NavArea Kind)
        {
            switch (Kind)
            {
                case NavArea.Slope:
                    return Color.Yellow;

                case NavArea.Crouch:
                case NavArea.Crawl:
                    return Color.Orange;

                case NavArea.ShallowWater:
                case NavArea.DeepWater:
                    return Color.DeepSkyBlue;

                case NavArea.DirtRoad:
                case NavArea.GravelRoad:
                case NavArea.PavedRoad:
                    return Color.Tan;

                default:
                    return new Color(80, 200, 90);
            }
        }
    }
}
