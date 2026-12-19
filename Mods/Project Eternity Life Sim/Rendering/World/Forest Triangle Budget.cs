using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Keeps the triangles the main view's trees draw under the tree triangle setting. The GPU's count of an earlier frame says how far
    // over or under the limit the trees are, and Scale grows or shrinks every level threshold of the color passes to match: a tree's
    // full mesh, its lighter levels and, less so, its impostor then start closer to the eye.
    public sealed class ForestTriangleBudget
    {
        // The most the thresholds grow: past it, trees turn to their lighter levels too close to the eye.
        const float LargestScale = 8f;
        // The most the impostor's threshold grows: a large impostor costs in pixels what it saves in triangles.
        const float LargestImpostorScale = 1.5f;

        public float Scale;
        // The triangles of the last frame the GPU counted.
        public long CountedTriangles;
        public bool HasCount;

        public ForestTriangleBudget()
        {
            Scale = 1f;
        }

        public float ImpostorScale
        {
            get
            {
                return Math.Min(Scale, LargestImpostorScale);
            }
        }

        // Moves Scale toward thresholds that keep Triangles under Limit. A Limit of 0 leaves every tree at its own thresholds. The trees
        // that keep a level fill a disc whose radius shrinks as the thresholds grow, so their triangles fall with the square of Scale.
        public void Adjust(long Triangles, long Limit)
        {
            CountedTriangles = Triangles;
            HasCount = true;
            if (Limit <= 0)
            {
                Scale = 1f;
                return;
            }

            if (Triangles > Limit)
            {
                float Step = Math.Min(MathF.Sqrt(Triangles / (float)Limit), 1.25f);
                Scale = Math.Min(LargestScale, Scale * Step);
            }
            else if (Triangles < Limit * 0.8f)
            {
                Scale = Math.Max(1f, Scale / 1.03f);
            }
        }
    }
}
