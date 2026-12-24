using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The light one model of a scene takes in the preview, kept while nothing changes it.
    /// </summary>
    public class SceneModelLight
    {
        private readonly DungeonLighting LastLighting;
        private Vector3 LastAmbient;
        private Matrix LastWorld;

        /// <summary>
        /// Null before the first lights.
        /// </summary>
        public SceneLighting DrawnLighting;

        /// <summary>
        /// The part of the light over full, which a second draw adds, and whether any face can take some.
        /// </summary>
        public SceneLighting ExcessLighting;
        public bool HasExcess;

        public SceneModelLight()
        {
            LastLighting = new DungeonLighting();
            LastAmbient = Vector3.Zero;
            LastWorld = Matrix.Identity;
            DrawnLighting = null;
            ExcessLighting = null;
            HasExcess = false;
        }

        /// <summary>
        /// The map's lights, their directions in the world, for the cloths.
        /// </summary>
        public DungeonLighting WorldLighting
        {
            get
            {
                return LastLighting;
            }
        }

        /// <summary>
        /// Takes the lights with that ambient for the model placed at World: new ones when one of them changed.
        /// </summary>
        public void SetLighting(DungeonLighting Lighting, Vector3 Ambient, Matrix World)
        {
            if (DrawnLighting == null || Ambient != LastAmbient || World != LastWorld || !HasSameLights(Lighting))
            {
                LastLighting.CopyFrom(Lighting);
                LastAmbient = Ambient;
                LastWorld = World;
                DrawnLighting = Lighting.CreateSceneLighting(Ambient, World, 0f);
                ExcessLighting = Lighting.CreateSceneLighting(Ambient, World, 1f);
                HasExcess = Lighting.CanPassFull(Ambient);
            }
        }

        private bool HasSameLights(DungeonLighting Lighting)
        {
            for (int L = 0; L < DungeonLighting.LightCount; ++L)
            {
                if (Lighting.ArrayLightDirection[L] != LastLighting.ArrayLightDirection[L] || Lighting.ArrayLightColor[L] != LastLighting.ArrayLightColor[L])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
