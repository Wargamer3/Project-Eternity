using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Keeps a character out of its own life while a scene plays it: no order, no physics and no animation of its own. It stands where the scene puts it.
    /// </summary>
    public sealed class SceneHold
    {
        private readonly PlayerCharacter Character;
        // Where its feet stood in its own life, in world coordinates with the height last, and where it looked.
        private readonly double OwnWorldX;
        private readonly double OwnWorldY;
        private readonly float OwnHeight;
        private readonly Matrix OwnRotation;
        private readonly float OwnBodyScale;
        // How far over its feet the character stood in its own life.
        private readonly float OwnClearance;
        public readonly SceneBody Body;
        // 1 draws the whole body, 0 hides it with its shadow.
        public float Opacity;
        // The face the scene gives the character.
        public SceneFacePose Face;
        // Where the body stands in the scene, for the eyes to turn to what is in it.
        public Matrix SceneWorld;
        // The lights the scene puts on the character; disabled while it leaves it to those of the world.
        public SceneLighting Lighting;
        // From the scene to what the pane being drawn shows.
        public Matrix RenderWorld;

        public SceneHold(PlayerCharacter Character)
        {
            this.Character = Character;
            Character.Orders.EndAllOrders();
            Character.Movement.OnBike = false;
            Character.Movement.MovementSpeed = Vector3.Zero;
            Character.Movement.ExternalSpeed = Vector3.Zero;
            // The physics keeps a character over the ground it stands on. The scene places its feet instead.
            Vector3 Feet = Character.Rendering.GetBodyWorld(Vector3.Zero).Translation;
            OwnClearance = Character.Position.Z - Feet.Y;
            Character.Position = new Vector3(Feet.X, Feet.Z, Feet.Y);
            MapContainer Corner = Character.SharedMapContex.CurrentMapInfo.MapMapContainer;
            OwnWorldX = Corner.OffsetX + Character.Position.X;
            OwnWorldY = Corner.OffsetY + Character.Position.Y;
            OwnHeight = Character.Position.Z;
            OwnRotation = Character.RotationMatrix;
            Character.Movement.SuspendTownBody();
            OwnBodyScale = Character.Animation.BodyScale;
            Body = new SceneBody(Character.Animation.BodyModel, CharacterAnimation.FindClip(Character.Animation.BodyModel, "Idle"));
            Opacity = 1f;
            Face = new SceneFacePose();
            SceneWorld = Matrix.Identity;
            Lighting = SceneLighting.Unlit;
            RenderWorld = Matrix.Identity;
            Character.SceneHold = this;
        }

        // The feet of the body, in world coordinates with the height last.
        public void Place(double WorldX, double WorldY, float Height, Matrix Rotation, float Scale)
        {
            ChunkCross.Settle(Character, Convert.ToSingle(WorldX), Convert.ToSingle(WorldY), Height);
            Character.RotationMatrix = Rotation;
            Character.Animation.BodyScale = Scale;
        }

        // Gives the body the pose of the scene. Its hair and clothes follow over the seconds since it was last shown.
        public void Show(float Seconds)
        {
            Body.Show();
            BodySprings Springs = Character.Animation.BodySprings;
            Springs.World = Character.Rendering.GetBodyWorld(ChunkOrigin.Near(Character.SharedMapContex.CurrentMapInfo));
            Springs.Seconds = Seconds;
            Springs.GatherFurniture(Character);
            Springs.Pose(Character.Animation.BodyModel);
            Character.Animation.PoseFace(Seconds);
        }

        // Puts the character back where the scene took it.
        public void PlaceBack()
        {
            Place(OwnWorldX, OwnWorldY, OwnHeight, OwnRotation, OwnBodyScale);
        }

        // Gives the character back to its own life where the scene left it.
        public void End()
        {
            Character.SceneHold = null;
            Character.Animation.BodyScale = OwnBodyScale;
            Character.Movement.RestoreTownBody();
            Character.Movement.SetPosition(Character.Position + new Vector3(0f, 0f, OwnClearance));
            Character.Animation.EndScenePose();
        }
    }
}
