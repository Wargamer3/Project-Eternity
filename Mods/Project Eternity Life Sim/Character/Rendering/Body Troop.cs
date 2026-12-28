using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bodies of an army that moves as one: the same body, drawn again in each of their places around the first one, all in step.
    public sealed class BodyTroop
    {
        // How many stand in the ring nearest to the middle.
        private const int InnerRingCount = 6;
        // How far from the middle the rings are, as shares of the space of the army.
        private const float SingleRingShare = .7f;
        private const float InnerRingShare = .45f;
        private const float OuterRingShare = .95f;

        public readonly CharacterAncestry.CharacterSizes MemberSize;
        // The places of the others, from the middle, on the ground.
        private readonly List<Vector2> ListPlace;

        public BodyTroop(int BodyCount, CharacterAncestry.CharacterSizes MemberSize, float SpaceRadiusUnits)
        {
            this.MemberSize = MemberSize;
            ListPlace = new List<Vector2>();
            int InnerCount = Math.Min(BodyCount - 1, InnerRingCount);
            int OuterCount = BodyCount - 1 - InnerCount;
            if (OuterCount == 0)
            {
                AddRing(InnerCount, SpaceRadiusUnits * SingleRingShare);
                return;
            }

            AddRing(InnerCount, SpaceRadiusUnits * InnerRingShare);
            AddRing(OuterCount, SpaceRadiusUnits * OuterRingShare);
        }

        private void AddRing(int MemberCount, float RadiusUnits)
        {
            for (int M = 0; M < MemberCount; M++)
            {
                float Angle = (M + .5f) * MathHelper.TwoPi / MemberCount;
                ListPlace.Add(new Vector2(MathF.Cos(Angle), MathF.Sin(Angle)) * RadiusUnits);
            }
        }

        // Where each of the others is drawn, the first body being drawn there: turned the same way, and on the ground under it.
        public List<Matrix> GetWorlds(PlayerCharacter Leader, Matrix LeaderWorld)
        {
            Vector3 Right = Vector3.Normalize(new Vector3(LeaderWorld.Right.X, 0f, LeaderWorld.Right.Z));
            Vector3 Ahead = Vector3.Cross(Vector3.Up, Right);
            MapInfo Frame = CombatFrame.FrameOf(Leader);
            float LeaderGround = CombatFrame.GetStandingHeight(Frame, Leader.Position);
            List<Matrix> ListWorld = new List<Matrix>();
            foreach (Vector2 Place in ListPlace)
            {
                Vector3 Offset = Right * Place.X + Ahead * Place.Y;
                Vector3 MemberPosition = Leader.Position + new Vector3(Offset.X, Offset.Z, 0f);
                Offset.Y = CombatFrame.GetStandingHeight(Frame, MemberPosition) - LeaderGround;
                Matrix MemberWorld = LeaderWorld;
                MemberWorld.Translation += Offset;
                ListWorld.Add(MemberWorld);
            }

            return ListWorld;
        }
    }
}
