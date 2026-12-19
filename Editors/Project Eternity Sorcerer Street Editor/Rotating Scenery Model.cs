using Microsoft.Xna.Framework;

namespace ProjectEternity.Editors.SorcererStreetMapEditor
{
    public class RotatingSceneryModel
    {
        public readonly string ModelName;
        public readonly Vector3 Position;
        public readonly float[] ArrayNativeYaw;

        public RotatingSceneryModel(string ModelName, Vector3 Position, float[] ArrayNativeYaw)
        {
            this.ModelName = ModelName;
            this.Position = Position;
            this.ArrayNativeYaw = ArrayNativeYaw;
        }
    }
}
