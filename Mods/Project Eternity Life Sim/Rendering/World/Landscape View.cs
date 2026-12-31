using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the eye sees past the loaded chunks: the map, or the land of the open dungeon floor it is in.
    public static class LandscapeView
    {
        // Null on the map and in the halls of a dungeon.
        public static OpenLandscape Landscape { get; private set; }

        // Eye in the world's frame, as the chunks' offsets use it.
        public static void Update(Vector3 Eye)
        {
            Landscape = null;
            DungeonPlace EyePlace = WorldStream.DungeonPlaces.GetPlaceAt(new Vector2(Eye.X, Eye.Z));
            if (EyePlace != null)
            {
                Landscape = EyePlace.Landscape;
            }
        }

        public static void Reset()
        {
            Landscape = null;
        }

        // Whether there is anything to draw there.
        public static bool HasHorizon()
        {
            return Landscape != null || HorizonSheet.Ready;
        }

        // How far up the shores in view the sand goes.
        public static float GetShoreScale()
        {
            if (Landscape != null)
            {
                return Landscape.GetShoreScale();
            }

            return TerrainMaterials.ShoreScale;
        }

        // The islands of a floor in the open sky, before the chunks draw the ground around the eye.
        public static void DrawIslands(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            if (Landscape != null && Landscape.Islands != null)
            {
                Landscape.Islands.Draw(Device, View, Projection);
            }
        }

        // What the islands of a floor in the open sky cast as shadows.
        public static void DrawIslandDepth(GraphicsDevice Device, Matrix LightView, Matrix LightProjection)
        {
            if (Landscape != null && Landscape.Islands != null)
            {
                Landscape.Islands.DrawDepth(Device, LightView, LightProjection);
            }
        }

        // The clouds between a floor in the open sky and the land under it, over the horizon.
        public static void DrawClouds(GraphicsDevice Device, Matrix View, Matrix Projection)
        {
            if (Landscape != null && Landscape.Clouds != null)
            {
                Landscape.Clouds.Draw(Device, View, Projection);
            }
        }

        public static FarGround GetFarGround()
        {
            if (Landscape != null)
            {
                return Landscape.FarGround;
            }

            return HorizonSheet.MapGround;
        }
    }
}
