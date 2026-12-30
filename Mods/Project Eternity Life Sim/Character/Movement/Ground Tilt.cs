using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A body that sits or lies is drawn along the slope of the ground under it. One on its feet stays upright.
    public sealed class GroundTilt
    {
        // How far from its middle the ground is measured, in meters.
        private const float LengthMeters = .6f;
        private const float WidthMeters = .3f;
        // The ground falls or rises by no more than this for each meter: farther, it is a step or an edge.
        private const float SteepestGrade = .7f;
        private const float FollowRate = 7f;
        private const float LeastGrade = .002f;

        private readonly PlayerCharacter Character;
        // How much the ground the drawn body follows rises along X and Y of the map.
        private Vector2 Grade;

        public GroundTilt(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public void Advance(bool IsLow, float Seconds)
        {
            Vector2 WantedGrade = Vector2.Zero;
            if (IsLow)
            {
                WantedGrade = MeasureGrade();
            }

            Grade += (WantedGrade - Grade) * (1f - MathF.Exp(-FollowRate * Seconds));
            if (!IsLow && Grade.Length() < LeastGrade)
            {
                Grade = Vector2.Zero;
            }
        }

        // What turns a body drawn upright, around its feet.
        public Matrix GetMatrix()
        {
            if (Grade == Vector2.Zero)
            {
                return Matrix.Identity;
            }

            Vector3 GroundNormal = Vector3.Normalize(new Vector3(-Grade.X, 1f, -Grade.Y));
            Vector3 Axis = Vector3.Normalize(new Vector3(GroundNormal.Z, 0f, -GroundNormal.X));
            return Matrix.CreateFromAxisAngle(Axis, MathF.Acos(MathHelper.Clamp(GroundNormal.Y, -1f, 1f)));
        }

        private Vector2 MeasureGrade()
        {
            float Yaw = ThirdPersonRig.YawOf(Character.RotationMatrix);
            Vector2 Ahead = new Vector2(MathF.Sin(Yaw), MathF.Cos(Yaw));
            Vector2 Aside = new Vector2(Ahead.Y, -Ahead.X);
            return Ahead * GetGrade(Ahead, LengthMeters) + Aside * GetGrade(Aside, WidthMeters);
        }

        // The mean of both halves, so that a step under one of them only counts for as much as a slope can.
        private float GetGrade(Vector2 Direction, float Meters)
        {
            float Way = Meters * PracticeMath.UnitsPerMeter;
            float Middle = GetHeight(Vector2.Zero);
            float Rise = (GetHeight(Direction * Way) - Middle) / Way;
            float Fall = (Middle - GetHeight(Direction * -Way)) / Way;
            return (MathHelper.Clamp(Rise, -SteepestGrade, SteepestGrade) + MathHelper.Clamp(Fall, -SteepestGrade, SteepestGrade)) * .5f;
        }

        private float GetHeight(Vector2 Offset)
        {
            return Character.Movement.TownGround(Character.Position.X + Offset.X, Character.Position.Y + Offset.Y).Height;
        }
    }
}
