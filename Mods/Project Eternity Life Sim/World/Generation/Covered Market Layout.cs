using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The timbers of the first covered markets, which older worlds still have.
    public static class CoveredMarketLayout
    {
        private const string Structure = "Content/Life Sim/Assets/Models/Imported/Abandoned Village/Structure/";
        private const string Post = Structure + "Market Timber Post.glb";
        private const string Brace = Structure + "Roof Frame 02.glb";
        private const string Beam = Structure + "Wood 02.glb";

        public static void RegisterSurfaces(Dictionary<string, SurfaceItem> DicFittedModels)
        {
            DicFittedModels.Add(Post, new SurfaceItem { ModelSize = new Vector3(0.13305f, 2.24825f, 0.11496f) - new Vector3(-0.13305f, -2.26301f, -0.10416f) });
            DicFittedModels.Add(Brace, new SurfaceItem { ModelSize = new Vector3(1.96900f, 2.33661f, 0.04993f) - new Vector3(-1.96899f, 0.26139f, -0.04992f) });
            DicFittedModels.Add(Beam, new SurfaceItem { ModelSize = new Vector3(0.13305f, 0.11496f, 2.26301f) - new Vector3(-0.13305f, -0.10416f, -2.24825f) });
        }
    }
}
