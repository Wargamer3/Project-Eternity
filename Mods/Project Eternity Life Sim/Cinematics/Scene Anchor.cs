using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The point of the world a scene counts its positions from: the origin of a building, or the middle of an area on the ground. The scene has Y up;
    /// the world has its height last.
    /// </summary>
    public sealed class SceneAnchor
    {
        private readonly double WorldX;
        private readonly double WorldY;
        private readonly float Height;

        public SceneAnchor(double WorldX, double WorldY, float Height)
        {
            this.WorldX = WorldX;
            this.WorldY = WorldY;
            this.Height = Height;
        }

        public static SceneAnchor FromLot(BuildingZone Lot)
        {
            return new SceneAnchor(Lot.OriginX, Lot.OriginY, Lot.Level);
        }

        public static SceneAnchor FromArea(WorldArea Area)
        {
            Vector2 Center = Area.GetCenter();
            Vector3 LocalCenter;
            MapInfo CenterChunk = ArenaGround.GetChunkAt(Center, out LocalCenter);
            return new SceneAnchor(Center.X, Center.Y, HeightField.Feet(CenterChunk, LocalCenter.X, LocalCenter.Y));
        }

        // From the scene to what the pane being drawn shows, which has an origin of its own.
        public Matrix GetRenderWorld()
        {
            return Matrix.CreateTranslation(Convert.ToSingle(WorldX - WorldAnchor.X), Height, Convert.ToSingle(WorldY - WorldAnchor.Z));
        }

        // Puts a held character where the scene wants its feet.
        public void PlaceCharacter(SceneHold Hold, Vector3 ScenePosition, Quaternion Rotation, float Scale)
        {
            Hold.Place(WorldX + ScenePosition.X, WorldY + ScenePosition.Z, Height + ScenePosition.Y, Matrix.CreateFromQuaternion(Rotation), Scale);
        }

        // Where a held character stands, for the scene.
        public Vector3 GetScenePosition(PlayerCharacter Character)
        {
            MapContainer Corner = Character.SharedMapContex.CurrentMapInfo.MapMapContainer;
            float SceneX = Convert.ToSingle(Corner.OffsetX - WorldX) + Character.Position.X;
            float SceneZ = Convert.ToSingle(Corner.OffsetY - WorldY) + Character.Position.Y;
            return new Vector3(SceneX, Character.Position.Z - Height, SceneZ);
        }
    }
}
