using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Where a wild creature goes: here and there in its habitat, or away from who scares it. It never walks into the water.
    /// </summary>
    public sealed class WildWay
    {
        private const float ShortestStroll = 4f * PracticeMath.UnitsPerMeter;
        private const float LongestStroll = 14f * PracticeMath.UnitsPerMeter;
        private const int StrollChoiceCount = 6;
        private const float RunLength = 12f * PracticeMath.UnitsPerMeter;
        // How far a run turns from straight away, on each side, and in how many steps.
        private const float TurnDegrees = 25f;
        private const int TurnCount = 5;
        // In units per second.
        private const float StrollSpeed = 1.2f * PracticeMath.UnitsPerMeter;
        private const float RunSpeed = 8f * PracticeMath.UnitsPerMeter;

        private readonly PlayerCharacter Body;
        private readonly WorldArea Habitat;
        public readonly WalkedWay Walked;

        public WildWay(PlayerCharacter Body, WorldArea Habitat)
        {
            this.Body = Body;
            this.Habitat = Habitat;
            Walked = new WalkedWay();
        }

        public bool IsWalking()
        {
            return Walked.ListPoint.Count > 0;
        }

        public void Stop()
        {
            Walked.ListPoint.Clear();
        }

        // It stays where it is when it finds nowhere to go.
        public void Stroll()
        {
            Vector3 BodyPoint = ArenaGround.GetWorldPosition(Body);
            for (int C = 0; C < StrollChoiceCount && !IsWalking(); C++)
            {
                float Length = MathHelper.Lerp(ShortestStroll, LongestStroll, Convert.ToSingle(RandomHelper.NextDouble()));
                Vector3 Place = BodyPoint + GetWay(Convert.ToSingle(RandomHelper.NextDouble()) * MathHelper.TwoPi) * Length;
                if (Habitat.Contains(new Vector2(Place.X, Place.Y), Habitat.LowestFloor))
                {
                    Walk(BodyPoint, Place, StrollSpeed);
                }
            }
        }

        // Back toward the middle of its habitat, which it left as it ran.
        public void StrollHome()
        {
            Vector3 BodyPoint = ArenaGround.GetWorldPosition(Body);
            Vector2 Center = Habitat.GetCenter();
            Vector3 ToCenter = new Vector3(Center.X - BodyPoint.X, Center.Y - BodyPoint.Y, 0f);
            float Heading = MathF.Atan2(ToCenter.Y, ToCenter.X);
            WalkAround(BodyPoint, Heading, Math.Min(LongestStroll, ToCenter.Length()), StrollSpeed);
        }

        public bool IsHome()
        {
            Vector3 BodyPoint = ArenaGround.GetWorldPosition(Body);
            return Habitat.Contains(new Vector2(BodyPoint.X, BodyPoint.Y), Habitat.LowestFloor);
        }

        public void RunFrom(Vector3 Threat)
        {
            Vector3 BodyPoint = ArenaGround.GetWorldPosition(Body);
            Vector3 Away = BodyPoint - Threat;
            WalkAround(BodyPoint, MathF.Atan2(Away.Y, Away.X), RunLength, RunSpeed);
        }

        // As close to the heading as the ground allows.
        private void WalkAround(Vector3 BodyPoint, float Heading, float Length, float Speed)
        {
            Stop();
            Walk(BodyPoint, BodyPoint + GetWay(Heading) * Length, Speed);
            for (int T = 1; T <= TurnCount && !IsWalking(); T++)
            {
                float Turn = T * MathHelper.ToRadians(TurnDegrees);
                Walk(BodyPoint, BodyPoint + GetWay(Heading + Turn) * Length, Speed);
                if (!IsWalking())
                {
                    Walk(BodyPoint, BodyPoint + GetWay(Heading - Turn) * Length, Speed);
                }
            }
        }

        private void Walk(Vector3 BodyPoint, Vector3 Place, float Speed)
        {
            Walked.ListPoint.AddRange(OpenGround.GetDryPoints(Body, BodyPoint, Place));
            Walked.Speed = Speed;
        }

        private static Vector3 GetWay(float Heading)
        {
            return new Vector3(MathF.Cos(Heading), MathF.Sin(Heading), 0f);
        }
    }
}
