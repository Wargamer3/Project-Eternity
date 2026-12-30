using System;
using System.Collections.Generic;
using DotRecast.Detour;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// What stands on a tile and just around it, in the space of the world, picked from what is known of the ground and the buildings. Only made and baked in the background.
    /// </summary>
    public sealed class PathTileSource
    {
        // Ground is needed this far past the edges of a tile, for the paths of two tiles to meet and keep the same distance from the walls.
        private const float Margin = NavMeshLimits.CellSize * 6f;

        public readonly PathTile Tile;
        // The change of the tile this shows.
        public readonly int Change;
        // Null when nothing can be walked on there.
        public DtMeshData Baked;
        private readonly NavSourceGeometry Ground;
        private readonly Vector2 Lowest;
        private readonly Vector2 Highest;
        // Null for the tile everyone shares.
        private readonly PathOwnChanges Changes;

        public PathTileSource(PathTile Tile)
            : this(Tile, null)
        {
        }

        public PathTileSource(PathTile Tile, PathOwnChanges Changes)
        {
            this.Tile = Tile;
            this.Changes = Changes;
            Change = Tile.GetChangeCount();
            Ground = new NavSourceGeometry();
            Vector2 HalfSize = new Vector2(PathTile.Side * .5f + Margin);
            Lowest = Tile.GetCenter() - HalfSize;
            Highest = Tile.GetCenter() + HalfSize;
        }

        // How far past the area of a shape the tiles it is a part of can start. A shape that only touches the edge of what a tile looks at counts too.
        public static float GetReach()
        {
            return Margin + 1f;
        }

        public void Bake(List<PathChunkGround> ListGround, List<PathStructure> ListStructure)
        {
            foreach (PathChunkGround KnownGround in ListGround)
            {
                AddChunk(KnownGround);
            }

            foreach (PathStructure KnownStructure in ListStructure)
            {
                AddBuilding(KnownStructure);
            }

            if (Changes != null)
            {
                AddOwnPieces();
            }

            Baked = PathTileBaker.Bake(Ground, Tile.X, Tile.Y);
        }

        public List<NavOffMeshLink> GetLinks()
        {
            return Ground.Links;
        }

        private void AddChunk(PathChunkGround ChunkGround)
        {
            Vector3 Shift = ChunkGround.Shift;
            if (!Touches(Shift.X, Shift.Y, Shift.X + ChunkGround.Span.X, Shift.Y + ChunkGround.Span.Y, 0f) && !ChunkGround.HasOverhang)
            {
                return;
            }

            Vector2 LocalLowest = Lowest - new Vector2(Shift.X, Shift.Y);
            Vector2 LocalHighest = Highest - new Vector2(Shift.X, Shift.Y);
            foreach (NavTriangle Triangle in ChunkGround.Ground.Triangles)
            {
                if (!Triangle.LiesOutside(LocalLowest, LocalHighest))
                {
                    AddGround(new NavTriangle(Triangle.A + Shift, Triangle.B + Shift, Triangle.C + Shift, Triangle.Area));
                }
            }

            foreach (NavOffMeshLink Link in ChunkGround.Ground.Links)
            {
                Vector3 Start = Link.Start + Shift;
                Vector3 End = Link.End + Shift;
                if (Touches(Start.X, Start.Y, Start.X, Start.Y, 0f) || Touches(End.X, End.Y, End.X, End.Y, 0f))
                {
                    Ground.Links.Add(new NavOffMeshLink(Link.Kind, Start, End));
                }
            }

            AddSolids(ChunkGround.Ground.Blockers, Shift);
            foreach (TreeTrunk Trunk in ChunkGround.Ground.Trunks)
            {
                TreeTrunk WorldTrunk = ChunkGround.GetWorldTrunk(Trunk);
                if (Touches(new PathShape(WorldTrunk)))
                {
                    Ground.Trunks.Add(WorldTrunk);
                }
            }
        }

        private void AddGround(NavTriangle WorldTriangle)
        {
            if (Changes == null)
            {
                Ground.Triangles.Add(WorldTriangle);
            }
            else
            {
                Changes.AddUncutGround(WorldTriangle, Lowest, Highest, Ground.Triangles);
            }
        }

        private void AddOwnPieces()
        {
            foreach (NavTriangle Surface in Changes.ListSurface)
            {
                if (Touches(new PathShape(Surface, Vector3.Zero)))
                {
                    Ground.Triangles.Add(Surface);
                }
            }

            foreach (NavOffMeshLink Link in Changes.ListLink)
            {
                if (Touches(Link.Start.X, Link.Start.Y, Link.Start.X, Link.Start.Y, 0f) || Touches(Link.End.X, Link.End.Y, Link.End.X, Link.End.Y, 0f))
                {
                    Ground.Links.Add(Link);
                }
            }

            AddSolids(Changes.ListSolid, Vector3.Zero);
        }

        private void AddBuilding(PathStructure Building)
        {
            if (Touches(Building.Bounds.Min.X, Building.Bounds.Min.Y, Building.Bounds.Max.X, Building.Bounds.Max.Y, PhysicsManager.CharacterRadius))
            {
                AddSolids(Building.ListSolid, Vector3.Zero);
            }
        }

        private void AddSolids(List<BoxVolume> ListSolid, Vector3 Shift)
        {
            foreach (BoxVolume Solid in ListSolid)
            {
                // Most are far from the tile: a look at a wider square around them comes first.
                float WidestReach = (Solid.Width + Solid.Length) * .5f + PhysicsManager.CharacterRadius;
                float X = Solid.Position.X + Shift.X;
                float Y = Solid.Position.Y + Shift.Y;
                if (X + WidestReach < Lowest.X || X - WidestReach > Highest.X || Y + WidestReach < Lowest.Y || Y - WidestReach > Highest.Y)
                {
                    continue;
                }

                if (Touches(new PathShape(Solid, Shift)))
                {
                    BoxVolume WorldSolid = Solid;
                    WorldSolid.Position += Shift;
                    Ground.Blockers.Add(WorldSolid);
                }
            }
        }

        private bool Touches(PathShape Shape)
        {
            return Touches(Shape.Lowest.X, Shape.Lowest.Y, Shape.Highest.X, Shape.Highest.Y, 0f);
        }

        private bool Touches(float MinX, float MinY, float MaxX, float MaxY, float Reach)
        {
            return MaxX + Reach >= Lowest.X && MinX - Reach <= Highest.X && MaxY + Reach >= Lowest.Y && MinY - Reach <= Highest.Y;
        }
    }
}
