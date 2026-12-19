using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public class RotatingScenery
    {
        public readonly int SceneryId;
        public readonly string PlatformModelName;
        public readonly Vector3 PlatformModelPosition;
        public readonly float[] ArrayPlatformNativeYaw;
        public readonly string RotationSoundPath;
        public readonly List<RotatingSceneryModel> ListModel;

        public RotatingScenery(int SceneryId, string PlatformModelName, Vector3 PlatformModelPosition, float[] ArrayPlatformNativeYaw, string RotationSoundPath)
        {
            this.SceneryId = SceneryId;
            this.PlatformModelName = PlatformModelName;
            this.PlatformModelPosition = PlatformModelPosition;
            this.ArrayPlatformNativeYaw = ArrayPlatformNativeYaw;
            this.RotationSoundPath = RotationSoundPath;
            ListModel = new List<RotatingSceneryModel>();
        }
    }
}
