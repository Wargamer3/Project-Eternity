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
        // The face the scene gives it: that of the last line it said, or of a face cue after it; neutral before its first one.
        public SceneDialoguePage.Expressions Expression;
        // The same face in detail, on its way from one expression to another and from one sound to the next, with its eyes. A game whose faces can show it uses it instead of
        // the two above.
        public readonly SceneFacePose Face;
        // The lights the scene puts on it, in the axes and at the places of the scene; disabled while the scene leaves it to the lights of the world. Without a direction, it only
        // adds point lights to those of the world.
        public SceneLighting Lighting;
        // The character of the world that holds it; null when it stands on its own, or when the scene's own model holds it.
        public CinematicWorldCharacter Holder { get; private set; }
        private bool IsHeld;
        private Matrix HeldWorld;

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
            Face = new SceneFacePose();
            Lighting = SceneLighting.Unlit;
        }

        /// <summary>
        /// Puts it in the hand of a model. The game can place it as any other: its position, rotation and scale are those it has in the scene.
        /// </summary>
        public void Hold(CinematicWorldCharacter Holder, Matrix HeldWorld)
        {
            this.Holder = Holder;
            this.HeldWorld = HeldWorld;
            IsHeld = true;
            if (!HeldWorld.Decompose(out Scale, out Rotation, out Position))
            {
                Position = HeldWorld.Translation;
                Rotation = Quaternion.Identity;
            }
        }

        public void LetGo()
        {
            Holder = null;
            IsHeld = false;
        }

        public Matrix GetWorldMatrix()
        {
            if (IsHeld)
            {
                return HeldWorld;
            }

            return Matrix.CreateScale(Scale) * Matrix.CreateFromQuaternion(Rotation) * Matrix.CreateTranslation(Position);
        }
    }
}
