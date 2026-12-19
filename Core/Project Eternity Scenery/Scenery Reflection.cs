using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A planar reflection of the scenery: each frame the scene mirrored in its plane, the points P of the scenery where Dot(PlaneNormal, P)
    /// equals PlaneDistance, is drawn into Target, cleared to ClearColor, which the materials naming TargetName read at their screen position.
    /// It leaves out those materials, and the terrain unless HasTerrain. It keeps what it last drew while the camera is below its plane or farther
    /// than MaxUpdateDistance from Location, when that distance is above 0. It is drawn only when a material reads it.
    /// </summary>
    public sealed class SceneryReflection
    {
        public readonly string TargetName;
        public readonly Vector3 PlaneNormal;
        public readonly float PlaneDistance;
        public readonly Vector3 Location;
        public readonly Vector3 ClearColor;
        public readonly bool HasTerrain;
        public readonly bool HasParticles;
        public readonly float MaxUpdateDistance;
        public readonly RenderTarget2D Target;
        public bool IsRead;
        public bool HasContents;

        public SceneryReflection(string TargetName, Vector3 PlaneNormal, float PlaneDistance, Vector3 Location, Vector3 ClearColor, bool HasTerrain, bool HasParticles,
            float MaxUpdateDistance, RenderTarget2D Target)
        {
            this.TargetName = TargetName;
            this.PlaneNormal = PlaneNormal;
            this.PlaneDistance = PlaneDistance;
            this.Location = Location;
            this.ClearColor = ClearColor;
            this.HasTerrain = HasTerrain;
            this.HasParticles = HasParticles;
            this.MaxUpdateDistance = MaxUpdateDistance;
            this.Target = Target;
        }
    }
}
