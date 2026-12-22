using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// _SET_WORLD_COORD: where a scene of a dungeon floor stands. Its script counts its places and its angles from there, as the floor's way in is never
    /// at the same place nor turned the same way.
    /// </summary>
    public class StoryEventOrigin
    {
        private Vector3 Position;
        private float Angle;

        public StoryEventOrigin()
        {
            Clear();
        }

        /// <summary>
        /// InitWorldCoord: the scene counts from the map itself.
        /// </summary>
        public void Clear()
        {
            Position = Vector3.Zero;
            Angle = 0f;
        }

        public void Set(Vector3 NewPosition, float NewAngle)
        {
            Position = NewPosition;
            Angle = NewAngle;
        }

        public Vector3 GetWorldPosition(Vector3 ScenePosition)
        {
            return Position + Vector3.Transform(ScenePosition, Matrix.CreateRotationY(Angle));
        }

        public Vector3 GetScenePosition(Vector3 WorldPosition)
        {
            return Vector3.Transform(WorldPosition - Position, Matrix.CreateRotationY(-Angle));
        }

        public float GetWorldAngle(float SceneAngle)
        {
            return MathHelper.WrapAngle(SceneAngle + Angle);
        }

        public float GetSceneAngle(float WorldAngle)
        {
            return MathHelper.WrapAngle(WorldAngle - Angle);
        }
    }
}
