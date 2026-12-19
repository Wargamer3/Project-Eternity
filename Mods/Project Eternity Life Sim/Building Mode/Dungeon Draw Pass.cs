using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One walk over a dungeon floor. Lights only offers candles; Shadow and Depth draw depth with DepthEffect; Color draws the picture;
    // Lightmap lists the model and pose of every piece of the floor for the Max bake, and whether it is a candle, without drawing.
    // View and Projection are the camera of this pass: the flame for Shadow, the player's camera otherwise.
    public class DungeonDrawPass
    {
        public enum Kinds { Lights, Shadow, Color, Depth, Lightmap, }

        public readonly Kinds Kind;
        public readonly Effect DepthEffect;
        public readonly Matrix View;
        public readonly Matrix Projection;
        public readonly BoundingFrustum Sight;
        // A horizontal voxel slice of the light bake: walls show it only their edges, so only floors, stairs, and ceilings are drawn.
        public readonly bool FloorsOnly;
        // Filled by a Lightmap pass, null in the others.
        public readonly List<string> ListLightmapModelPath;
        public readonly List<Matrix> ListLightmapWorld;
        public readonly List<bool> ListLightmapFixture;

        public DungeonDrawPass(Kinds Kind, Effect DepthEffect, Matrix View, Matrix Projection)
            : this(Kind, DepthEffect, View, Projection, false)
        {
        }

        // A Lightmap pass, which adds every piece to the lists.
        public DungeonDrawPass(List<string> ListLightmapModelPath, List<Matrix> ListLightmapWorld, List<bool> ListLightmapFixture)
            : this(Kinds.Lightmap, null, Matrix.Identity, Matrix.Identity, false)
        {
            this.ListLightmapModelPath = ListLightmapModelPath;
            this.ListLightmapWorld = ListLightmapWorld;
            this.ListLightmapFixture = ListLightmapFixture;
        }

        public DungeonDrawPass(Kinds Kind, Effect DepthEffect, Matrix View, Matrix Projection, bool FloorsOnly)
        {
            this.FloorsOnly = FloorsOnly;
            this.Kind = Kind;
            this.DepthEffect = DepthEffect;
            this.View = View;
            this.Projection = Projection;
            Sight = new BoundingFrustum(View * Projection);
        }

        // Whether the pass takes a piece within Bounds. A Lightmap pass takes every piece, wherever its camera is.
        public bool Takes(BoundingSphere Bounds)
        {
            if (Kind == Kinds.Lightmap)
            {
                return true;
            }

            return Sight.Intersects(Bounds);
        }

        public bool DrawsDepth()
        {
            return Kind == Kinds.Shadow || Kind == Kinds.Depth;
        }

        // Walls between the camera and the party are left out of the picture and of the camera depth.
        public bool CutsAway()
        {
            return Kind == Kinds.Color || Kind == Kinds.Depth;
        }
    }
}
