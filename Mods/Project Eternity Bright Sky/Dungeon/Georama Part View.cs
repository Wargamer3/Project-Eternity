using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a placed georama part put on the floor: the part it shows, its model, its collision and camera triangles and its placed sounds,
    /// all taken away again when the part is moved, picked up or re-tiled.
    /// </summary>
    public class GeoramaPartView
    {
        public readonly GeoramaPlacedPart Part;

        /// <summary>
        /// Its model, set once placed; null when the model is missing.
        /// </summary>
        public PlacedPartModel Model;

        /// <summary>
        /// The file of its model, read again for a frame a script moves.
        /// </summary>
        public string ModelPath;
        public readonly List<CollisionTriangle> ListTriangle;
        public readonly List<CollisionTriangle> ListCameraTriangle;
        public readonly List<DungeonSceneFunction> ListSoundFunction;

        /// <summary>
        /// Its water, drawn after every part: DrawWater's water cells on a river, bridge or pond cell, then after the refracting surface
        /// DrawRipple's ripples, turned with it.
        /// </summary>
        public readonly List<PlacedPartModel> ListWaterModel;
        public readonly List<PlacedPartModel> ListRippleModel;

        public GeoramaPartView(GeoramaPlacedPart Part)
        {
            this.Part = Part;
            Model = null;
            ModelPath = string.Empty;
            ListTriangle = new List<CollisionTriangle>();
            ListCameraTriangle = new List<CollisionTriangle>();
            ListSoundFunction = new List<DungeonSceneFunction>();
            ListWaterModel = new List<PlacedPartModel>();
            ListRippleModel = new List<PlacedPartModel>();
        }
    }
}
