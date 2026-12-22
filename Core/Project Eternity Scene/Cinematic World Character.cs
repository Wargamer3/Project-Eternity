using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// A character the game world lends to a scene: its model, which stays owned by the world, and where it stands.
    /// </summary>
    public sealed class CinematicWorldCharacter
    {
        public readonly string Name;
        public readonly Animated3DModel Model;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
        public float Opacity;

        public CinematicWorldCharacter(string Name, Animated3DModel Model, Vector3 Position, Quaternion Rotation, Vector3 Scale)
        {
            this.Name = Name;
            this.Model = Model;
            this.Position = Position;
            this.Rotation = Rotation;
            this.Scale = Scale;
            Opacity = 1;
        }

        public Matrix GetWorldMatrix()
        {
            return Matrix.CreateScale(Scale) * Matrix.CreateFromQuaternion(Rotation) * Matrix.CreateTranslation(Position);
        }
    }
}
