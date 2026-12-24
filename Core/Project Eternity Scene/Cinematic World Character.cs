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
        public readonly IPosedModel Model;
        public Vector3 Position;
        public Quaternion Rotation;
        public Vector3 Scale;
        public float Opacity;
        // The name it says its lines under when the scene uses neither its name in the scene nor the one above.
        public string SpeakerName;
        // What the line on screen gives to its mouth; at rest while it says nothing.
        public VoiceMouthMovement.MouthShapes MouthShape;
        // The face the last line it said gives it; neutral before its first one.
        public SceneDialoguePage.Expressions Expression;

        public CinematicWorldCharacter(string Name, IPosedModel Model, Vector3 Position, Quaternion Rotation, Vector3 Scale)
        {
            this.Name = Name;
            this.Model = Model;
            this.Position = Position;
            this.Rotation = Rotation;
            this.Scale = Scale;
            Opacity = 1;
            SpeakerName = Name;
            MouthShape = VoiceMouthMovement.MouthShapes.AtRest;
            Expression = SceneDialoguePage.Expressions.Neutral;
        }

        public Matrix GetWorldMatrix()
        {
            return Matrix.CreateScale(Scale) * Matrix.CreateFromQuaternion(Rotation) * Matrix.CreateTranslation(Position);
        }
    }
}
