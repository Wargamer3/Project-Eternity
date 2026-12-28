using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// Where a Cepter walks: back and forth along the stops of their way, each one in a straight line from the one before.
    /// </summary>
    public sealed class CepterWay
    {
        // They feel the ground this far ahead at a time.
        private const float LegLength = 8f * PracticeMath.UnitsPerMeter;
        private const float ReachedDistance = 1.5f * PracticeMath.UnitsPerMeter;
        // In units per second.
        private const float StrollSpeed = 1.5f * PracticeMath.UnitsPerMeter;
        private const float HurrySpeed = 3f * PracticeMath.UnitsPerMeter;
        // In radians, from what the one they meet faces.
        private const float SideAngle = 0.6f;
        private const float NearDistance = 0.5f * PracticeMath.UnitsPerMeter;

        private readonly PlayerCharacter Body;
        private readonly List<Vector2> ListStop;
        public readonly WalkedWay Walked;
        private int NextStopIndex;
        private bool IsGoingBack;

        public CepterWay(PlayerCharacter Body, List<Vector2> ListStop, int FirstStopIndex)
        {
            this.Body = Body;
            this.ListStop = ListStop;
            Walked = new WalkedWay();
            NextStopIndex = FirstStopIndex;
        }

        public bool IsWalking()
        {
            return Walked.ListPoint.Count > 0;
        }

        public void Stop()
        {
            Walked.ListPoint.Clear();
        }

        public bool IsAtStop()
        {
            return Vector2.Distance(GetPlace(), ListStop[NextStopIndex]) <= ReachedDistance;
        }

        public void ChooseNextStop()
        {
            if (NextStopIndex == ListStop.Count - 1)
            {
                IsGoingBack = true;
            }
            else if (NextStopIndex == 0)
            {
                IsGoingBack = false;
            }

            if (IsGoingBack)
            {
                NextStopIndex = MathHelper.Max(0, NextStopIndex - 1);
            }
            else
            {
                NextStopIndex = MathHelper.Min(ListStop.Count - 1, NextStopIndex + 1);
            }
        }

        // One more leg toward the next stop. They stay where they are when something stands in the way, and try again later.
        public void WalkOn()
        {
            WalkToward(ListStop[NextStopIndex], StrollSpeed);
        }

        // Next to someone, and to one side of what they face: the camera behind them sees both.
        public void WalkTo(PlayerCharacter MetPerson, float Distance)
        {
            Vector3 PersonPoint = ArenaGround.GetWorldPosition(MetPerson);
            Vector2 PersonPlace = new Vector2(PersonPoint.X, PersonPoint.Y);
            Vector2 FromPerson = GetPlace() - PersonPlace;
            float Facing = MathF.Atan2(MetPerson.RotationMatrix.M31, MetPerson.RotationMatrix.M33);
            float Side = MathHelper.WrapAngle(MathF.Atan2(FromPerson.X, FromPerson.Y) - Facing);
            if (MathF.Abs(Side) < SideAngle)
            {
                Side = MathF.CopySign(SideAngle, Side);
            }

            Vector2 MeetingPlace = PersonPlace + new Vector2(MathF.Sin(Facing + Side), MathF.Cos(Facing + Side)) * Distance;
            if (Vector2.Distance(GetPlace(), MeetingPlace) <= NearDistance)
            {
                Stop();
                return;
            }

            WalkToward(MeetingPlace, HurrySpeed);
        }


        private void WalkToward(Vector2 Destination, float Speed)
        {
            Stop();
            Vector3 BodyPoint = ArenaGround.GetWorldPosition(Body);
            Vector2 Leg = Destination - GetPlace();
            if (Leg.Length() > LegLength)
            {
                Leg *= LegLength / Leg.Length();
            }

            Walked.ListPoint.AddRange(OpenGround.GetDryPoints(Body, BodyPoint, BodyPoint + new Vector3(Leg.X, Leg.Y, 0f)));
            Walked.Speed = Speed;
        }

        private Vector2 GetPlace()
        {
            Vector3 BodyPoint = ArenaGround.GetWorldPosition(Body);
            return new Vector2(BodyPoint.X, BodyPoint.Y);
        }
    }
}
