using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons that lie in the world where they were thrown, dropped or knocked out of a hand.
    public static class DroppedWeaponDraw
    {
        // A weapon is only a few pixels long from farther away.
        private const float ViewDistance = 60f * PracticeMath.UnitsPerMeter;
        // The scale of a standing human body, whose hands the weapons are made for. What made a body bigger no longer acts on the weapon it let go of.
        private const float HandScale = PhysicsManager.CharacterLength / 35.42f;
        // The blades that a weapon lays down hold it this high over the ground.
        private const float GrassDepth = .08f * PracticeMath.UnitsPerMeter;
        // A weapon this close to the height of the ground lies on it, and not on a floor laid over it.
        private const float GroundTolerance = .5f;

        public static void Draw(GraphicsDevice Device, MapInfo Chunk, Vector3 Shift, in PieceSight Sight)
        {
            if (Chunk.ListDroppedWeapon.Count == 0)
            {
                return;
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            BoundingFrustum Frustum = new BoundingFrustum(Sight.View * Sight.Projection);
            foreach (DroppedWeapon ActiveDrop in Chunk.ListDroppedWeapon)
            {
                Vector3 Place = ChunkOrigin.ModelWorld(ActiveDrop.Position, Shift);
                WeaponVisual Look = ActiveDrop.Weapon.GetShownVisual();
                bool IsOnHiddenFloor = Sight.HideAbove && ActiveDrop.InteractionFloor > Sight.ShownFloor;
                if (Look == null || IsOnHiddenFloor || Vector3.DistanceSquared(Place, Sight.Eye) > ViewDistance * ViewDistance)
                {
                    continue;
                }

                BoundingBox ModelBounds = Look.GetModelBounds(Resources);
                float Radius = Vector3.Distance(ModelBounds.Min, ModelBounds.Max) * Look.Scale * HandScale;
                if (!Frustum.Intersects(new BoundingSphere(Place, Radius)))
                {
                    continue;
                }

                if (GetGroundNormal(Chunk, ActiveDrop.Position, out Vector3 GroundNormal) && PictureOptions.Grass > 0)
                {
                    Place.Y += Chunk.Heights.ReadBlend(ActiveDrop.Position.X, ActiveDrop.Position.Y).X * GrassDepth;
                }

                Matrix World = GetLyingWorld(ActiveDrop, Look, ModelBounds, Place, GroundNormal);
                float HiddenSky = RockCover.GetHiddenSky(Chunk, ActiveDrop.Position.X, ActiveDrop.Position.Y, ActiveDrop.Position.Z + PracticeMath.UnitsPerMeter);
                Look.DrawAt(Resources, Sight.View, Sight.Projection, World, LifeSimModelLighting.UnderRock(LifeSimModelLighting.World, HiddenSky));
            }
        }

        // The weapon rests on its flattest side.
        private static Matrix GetLyingWorld(DroppedWeapon Drop, WeaponVisual Look, BoundingBox ModelBounds, Vector3 Place, Vector3 GroundNormal)
        {
            Vector3 Size = ModelBounds.Max - ModelBounds.Min;
            float Thickness = Size.Y;
            Matrix OnItsSide = Matrix.Identity;
            if (Size.Z <= Size.X && Size.Z <= Size.Y)
            {
                Thickness = Size.Z;
                OnItsSide = Matrix.CreateRotationX(-MathHelper.PiOver2);
            }
            else if (Size.X <= Size.Y)
            {
                Thickness = Size.X;
                OnItsSide = Matrix.CreateRotationZ(MathHelper.PiOver2);
            }

            // Each weapon keeps a direction of its own, so those that fell at the same place do not cover each other.
            float Angle = MathHelper.ToRadians(Drop.Weapon.GetHashCode() % 360);
            Vector3 Heading = new Vector3(MathF.Sin(Angle), 0f, MathF.Cos(Angle));
            Heading -= GroundNormal * Vector3.Dot(Heading, GroundNormal);
            return Matrix.CreateTranslation((ModelBounds.Min + ModelBounds.Max) * -.5f) * OnItsSide * Matrix.CreateTranslation(0f, Thickness * .5f, 0f)
                * Matrix.CreateScale(Look.Scale * HandScale) * Matrix.CreateWorld(Place, Vector3.Normalize(Heading), GroundNormal);
        }

        // False for a weapon that lies on a floor or on a piece, which are level, instead of the ground itself.
        private static bool GetGroundNormal(MapInfo Chunk, Vector3 Position, out Vector3 GroundNormal)
        {
            GroundNormal = Vector3.Up;
            float Ceiling = Position.Z + GroundTolerance;
            if (Chunk.Heights != null && Chunk.Heights.SampleGround(Position.X, Position.Y, Ceiling, out float Height, out float SlopeX, out float SlopeY)
                && Math.Abs(Height - Position.Z) < GroundTolerance)
            {
                GroundNormal = Vector3.Normalize(new Vector3(-SlopeX, 1f, -SlopeY));
                return true;
            }

            return false;
        }
    }
}
