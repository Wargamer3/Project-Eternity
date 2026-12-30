using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The first route of a game makes the runtime compile the whole search, which would hold the game for several pictures. This goes through the search in the background before anyone
    /// needs it, on ground that belongs to no world.
    /// </summary>
    public static class PathRehearsal
    {
        // A walk around walls, then one up a ladder.
        public static void Run()
        {
            float Side = PathTile.Side * 2f;
            NavSourceGeometry Ground = new NavSourceGeometry();
            AddFlatGround(Ground, Vector3.Zero, new Vector3(Side, Side, 0f));
            Vector3 LandingCorner = new Vector3(Side * .5f, Side * .75f, PathTile.Side);
            AddFlatGround(Ground, LandingCorner, new Vector3(Side, Side, LandingCorner.Z));
            Ground.Links.Add(new NavOffMeshLink(Traversal.Ladder, new Vector3(Side * .75f, Side * .6f, 0f), new Vector3(Side * .75f, Side * .85f, LandingCorner.Z)));
            for (int W = 1; W <= 3; W++)
            {
                BoxVolume Wall = new BoxVolume();
                Wall.Position = new Vector3(Side * .2f * W, Side * (.3f + .1f * (W % 2)), 0f);
                Wall.Width = 8f;
                Wall.Length = Side * .5f;
                Wall.Height = NavMeshLimits.StandingHeight;
                Ground.Blockers.Add(Wall);
            }

            ChunkNavMesh Mesh = ChunkNavMesh.Bake(Ground);
            PathSearchArea Area = new PathSearchArea(Vector2.Zero, new Vector2(Side, Side));
            Vector3 Start = new Vector3(Side * .1f, Side * .3f, 0f);
            Vector3 Landing = new Vector3(Side * .75f, Side * .9f, LandingCorner.Z);
            Mesh.Find(Start, new Vector3(Side * .9f, Side * .3f, 0f), new TraversalCapabilities(), RouteStyle.Direct, false, 1f, Area);
            Mesh.Find(Start, Landing, new TraversalCapabilities(), RouteStyle.Direct, false, null, Area);
        }

        private static void AddFlatGround(NavSourceGeometry Ground, Vector3 Lowest, Vector3 Highest)
        {
            Vector3 Left = new Vector3(Lowest.X, Highest.Y, Lowest.Z);
            Vector3 Right = new Vector3(Highest.X, Lowest.Y, Lowest.Z);
            Ground.Triangles.Add(new NavTriangle(Lowest, Left, Highest, NavArea.Ground));
            Ground.Triangles.Add(new NavTriangle(Lowest, Highest, Right, NavArea.Ground));
        }
    }
}
