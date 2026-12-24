using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a dungeon hides from an eye above its halls, as in a fight, so that nothing it is built of stands in front of what the eye watches. A ceiling shows only from
    // below. A wall shows only its front, and only when the one the eye watches stands before it too, the whole width of its body. A pillar
    // shows unless it stands between them.
    public sealed class DungeonCutaway
    {
        // How far a body reaches from its middle.
        const float BodyReach = 0.3f * PracticeMath.UnitsPerMeter;

        // On the ground of the drawn scene.
        readonly Vector2 Eye;
        readonly Vector2 Focus;
        readonly float EyeHeight;

        public DungeonCutaway(Vector3 Eye, Vector3 Focus)
        {
            this.Eye = new Vector2(Eye.X, Eye.Z);
            this.Focus = new Vector2(Focus.X, Focus.Z);
            EyeHeight = Eye.Y;
        }

        // Shift takes the stone's own frame to the drawn scene.
        public bool Hides(BuildingItem Stone, Vector3 Shift)
        {
            if (DungeonMasonry.IsCeiling(Stone))
            {
                return EyeHeight > Stone.Position.Z + Shift.Y;
            }

            if (DungeonMasonry.IsPillar(Stone))
            {
                return IsBetween(Stone, Shift);
            }

            return DungeonMasonry.IsHallWall(Stone) && IsPastFront(Stone.Body, Stone.Length * 0.5f, Shift);
        }

        // A lamp goes with the wall it hangs on.
        public bool Hides(FurnitureItem Fixture, Vector3 Shift)
        {
            return DungeonTheme.HasLamp(Fixture.Interaction) && IsPastFront(Fixture.Body, Fixture.Length * -0.5f, Shift);
        }

        bool IsBetween(BuildingItem Pillar, Vector3 Shift)
        {
            Vector2 Middle = new Vector2(Pillar.Position.X + Shift.X, Pillar.Position.Y + Shift.Z);
            Vector2 Look = Focus - Eye;
            float Along = MathHelper.Clamp(Vector2.Dot(Middle - Eye, Look) / MathF.Max(Look.LengthSquared(), 1f), 0f, 1f);
            float PillarReach = new Vector2(Pillar.Width, Pillar.Length).Length() * 0.5f;
            return Along < 1f && Vector2.Distance(Middle, Eye + Look * Along) < PillarReach + BodyReach;
        }

        // FrontDistance goes from the middle of the piece to the front of the wall. A body that reaches past the front stands in an opening beside the wall.
        bool IsPastFront(BoxVolume Body, float FrontDistance, Vector3 Shift)
        {
            Vector2 Facing = new Vector2(-MathF.Sin(Body.Angle), MathF.Cos(Body.Angle));
            Vector2 Front = new Vector2(Body.Position.X + Shift.X, Body.Position.Y + Shift.Z) + Facing * FrontDistance;
            return Vector2.Dot(Eye - Front, Facing) < 0f || Vector2.Dot(Focus - Front, Facing) < BodyReach;
        }
    }
}
