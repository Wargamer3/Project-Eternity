using Microsoft.Xna.Framework;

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
