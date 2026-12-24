using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons that fight on their own, in the air.
    public static class FreedWeaponDraw
    {
        private const float ViewDistance = 120f * PracticeMath.UnitsPerMeter;
        // The scale of a standing human body, whose hands the weapons are made for.
        private const float HandScale = PhysicsManager.CharacterLength / 35.42f;

        public static void Draw(GraphicsDevice Device, MapInfo Chunk, Vector3 Shift, in PieceSight Sight)
        {
            if (Chunk.ListFreedWeapon.Count == 0)
            {
                return;
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            BoundingFrustum Frustum = new BoundingFrustum(Sight.View * Sight.Projection);
            foreach (FreedWeapon ActiveWeapon in Chunk.ListFreedWeapon)
            {
                WeaponVisual Look = ActiveWeapon.Weapon.GetShownVisual();
                Vector3 Grip = ActiveWeapon.Motion.GetGrip();
                Vector3 DrawnGrip = ChunkOrigin.ModelWorld(Grip, Shift);
                bool IsOnHiddenFloor = Sight.HideAbove && BuildFloor.Index(ActiveWeapon.Position.Z) > Sight.ShownFloor;
                if (Look == null || IsOnHiddenFloor || Vector3.DistanceSquared(DrawnGrip, Sight.Eye) > ViewDistance * ViewDistance)
                {
                    continue;
                }

                BoundingBox ModelBounds = Look.GetModelBounds(Resources);
                float Scale = Look.Scale * HandScale;
                if (!Frustum.Intersects(new BoundingSphere(DrawnGrip, Vector3.Distance(ModelBounds.Min, ModelBounds.Max) * Scale)))
                {
                    continue;
                }

                Vector3 Blade = ChunkOrigin.ModelWorld(ActiveWeapon.Motion.GetBladeDirection(), Vector3.Zero);
                Vector3 Edge = ChunkOrigin.ModelWorld(ActiveWeapon.Motion.GetEdgeDirection(), Vector3.Zero);
                Matrix World = GetEdgeTurn(ModelBounds) * Matrix.CreateScale(Scale) * Matrix.CreateWorld(DrawnGrip, Edge, Blade);
                float HiddenSky = RockCover.GetHiddenSky(Chunk, Grip.X, Grip.Y, Grip.Z);
                Look.DrawAt(Resources, Sight.View, Sight.Projection, World, LifeSimModelLighting.UnderRock(LifeSimModelLighting.World, HiddenSky));
            }
        }

        // A blade is wide from edge to edge and thin across. The model points up along its blade, and its edge is turned to face ahead.
        private static Matrix GetEdgeTurn(BoundingBox ModelBounds)
        {
            Vector3 Size = ModelBounds.Max - ModelBounds.Min;
            if (Size.X > Size.Z)
            {
                return Matrix.CreateRotationY(MathHelper.PiOver2);
            }

            return Matrix.Identity;
        }
    }
}
