using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What a scene's camera shows at one moment.
    /// </summary>
    public sealed class SceneCameraPose
    {
        public Vector3 Position;
        public Vector3 Target;
        public float FieldOfView;
        public float Roll;

        public SceneCameraPose(Vector3 Position, Vector3 Target, float FieldOfView, float Roll)
        {
            this.Position = Position;
            this.Target = Target;
            this.FieldOfView = FieldOfView;
            this.Roll = Roll;
        }
    }
}
