using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a released weapon shows in the air, in the frame of its chunk: it hovers with its point up, flies point first, and swings at its target. A motion started while
    // another one still plays, as in real time, follows it.
    public sealed class FreedWeaponMotion
    {
        private const float FlightUnitsPerSecond = 10f * PracticeMath.UnitsPerMeter;
        // How high over the ground its grip hovers, and how far it goes up and down.
        private const float HoverHeight = .55f * PhysicsManager.CharacterLength;
        private const float BobHeight = .04f * PracticeMath.UnitsPerMeter;
        private const float BobSeconds = 2.4f;
        // How far its blade leans from the vertical to where it heads.
        private const float HoverLean = .35f;
        private const float FlightLean = 1.45f;
        private const float RaisedLean = -.8f;
        private const float SwungLean = 2f;
        // How fast it turns, leans and leaves the hand of its wielder: the share of the way left it makes up in a second, taken frame by frame.
        private const float TurnRate = 14f;
        private const float RaiseSeconds = .3f;
        private const float SwingSeconds = .18f;
        private const float RecoverSeconds = .45f;
        // The share of its swing at which the blade meets the target.
        private const float ContactShare = .7f;
        // Where its grip is as it swings: before its target, or beside it for a blow that misses. It pulls back first by a share of the way there.
        private const float SwingHeight = .72f * PhysicsManager.CharacterLength;
        private const float SwingDistance = .65f * PracticeMath.UnitsPerMeter;
        private const float MissAside = .6f * PracticeMath.UnitsPerMeter;
        private const float PullBackShare = -.12f;

        // Where the feet of a creature in its place would be.
        private Vector3 Place;
        // How far from its place it hovers until its first flight: beside its wielder, by the hand that released it.
        private Vector3 HandOffset;
        // The points left to fly through.
        private readonly List<Vector3> ListFlightPoint;
        private bool IsBlowing;
        private float BlowSeconds;
        private Vector3 BlowTarget;
        private bool HitsTarget;
        private float HoverSeconds;
        // Its heading around the vertical.
        private float Yaw;
        private float Lean;
        // The share of the way from where it hovers to where it swings.
        private float LungeShare;

        public FreedWeaponMotion(Vector3 Place, Vector3 HandOffset, float Yaw)
        {
            this.Place = Place;
            this.HandOffset = HandOffset;
            this.Yaw = Yaw;
            ListFlightPoint = new List<Vector3>();
            Lean = HoverLean;
        }

        // True once its flights and its blows are over.
        public bool IsHovering()
        {
            return ListFlightPoint.Count == 0 && !IsBlowing;
        }

        // Its chunk changed: what it does goes on in the frame of the new one.
        public void ChangeFrame(MapInfo PreviousFrame, MapInfo NewFrame)
        {
            Place = ChunkOrigin.Rebase(Place, PreviousFrame, NewFrame);
            BlowTarget = ChunkOrigin.Rebase(BlowTarget, PreviousFrame, NewFrame);
            for (int P = 0; P < ListFlightPoint.Count; P++)
            {
                ListFlightPoint[P] = ChunkOrigin.Rebase(ListFlightPoint[P], PreviousFrame, NewFrame);
            }
        }

        // Returns the seconds of the flight.
        public float StartFlight(List<Vector3> ListPoint)
        {
            ListFlightPoint.AddRange(ListPoint);
            return PracticeMath.LengthOf(ListPoint) / FlightUnitsPerSecond;
        }

        // Returns the seconds until the blow reaches the target.
        public float StartBlow(Vector3 TargetPosition, bool HitsTarget)
        {
            BlowTarget = TargetPosition;
            this.HitsTarget = HitsTarget;
            BlowSeconds = 0f;
            IsBlowing = true;
            return RaiseSeconds + SwingSeconds * ContactShare;
        }

        public void Advance(float Seconds)
        {
            HoverSeconds += Seconds;
            if (ListFlightPoint.Count > 0)
            {
                TurnTo(ListFlightPoint[ListFlightPoint.Count - 1], Seconds);
                LeanTo(FlightLean, Seconds);
                HandOffset -= HandOffset * Math.Min(1f, TurnRate * Seconds);
                AdvanceFlight(FlightUnitsPerSecond * Seconds);
            }
            else if (IsBlowing)
            {
                TurnTo(BlowTarget, Seconds);
                AdvanceBlow(Seconds);
            }
            else
            {
                LeanTo(HoverLean, Seconds);
            }
        }

        // Where its grip is.
        public Vector3 GetGrip()
        {
            Vector3 HoverGrip = Place + HandOffset + Vector3.UnitZ * (HoverHeight + BobHeight * MathF.Sin(HoverSeconds * MathHelper.TwoPi / BobSeconds));
            if (LungeShare == 0f)
            {
                return HoverGrip;
            }

            Vector3 Heading = GetHeading();
            Vector3 SwingGrip = BlowTarget + Vector3.UnitZ * SwingHeight - Heading * SwingDistance;
            if (!HitsTarget)
            {
                SwingGrip += new Vector3(-Heading.Y, Heading.X, 0f) * MissAside;
            }

            return Vector3.Lerp(HoverGrip, SwingGrip, LungeShare);
        }

        // The way its blade points from its grip.
        public Vector3 GetBladeDirection()
        {
            return Vector3.UnitZ * MathF.Cos(Lean) + GetHeading() * MathF.Sin(Lean);
        }

        // The way its edge faces, square to its blade.
        public Vector3 GetEdgeDirection()
        {
            return GetHeading() * MathF.Cos(Lean) - Vector3.UnitZ * MathF.Sin(Lean);
        }

        private Vector3 GetHeading()
        {
            return new Vector3(MathF.Cos(Yaw), MathF.Sin(Yaw), 0f);
        }

        private void AdvanceFlight(float UnitsLeft)
        {
            while (ListFlightPoint.Count > 0 && UnitsLeft > 0f)
            {
                float Distance = Vector3.Distance(Place, ListFlightPoint[0]);
                if (Distance > UnitsLeft)
                {
                    Place = Vector3.Lerp(Place, ListFlightPoint[0], UnitsLeft / Distance);
                    return;
                }

                UnitsLeft -= Distance;
                Place = ListFlightPoint[0];
                ListFlightPoint.RemoveAt(0);
            }
        }

        // It draws back with its blade raised, swings through its target, then comes back to where it hovers.
        private void AdvanceBlow(float Seconds)
        {
            BlowSeconds += Seconds;
            float SwungSeconds = BlowSeconds - RaiseSeconds;
            float RecoveredSeconds = SwungSeconds - SwingSeconds;
            if (SwungSeconds < 0f)
            {
                float RaiseShare = MathHelper.SmoothStep(0f, 1f, BlowSeconds / RaiseSeconds);
                Lean = MathHelper.Lerp(HoverLean, RaisedLean, RaiseShare);
                LungeShare = PullBackShare * RaiseShare;
            }
            else if (RecoveredSeconds < 0f)
            {
                float SwingShare = SwungSeconds / SwingSeconds;
                Lean = MathHelper.Lerp(RaisedLean, SwungLean, SwingShare);
                LungeShare = MathHelper.Lerp(PullBackShare, 1f, Math.Min(1f, SwingShare / ContactShare));
            }
            else
            {
                float RecoverShare = MathHelper.SmoothStep(0f, 1f, RecoveredSeconds / RecoverSeconds);
                Lean = MathHelper.Lerp(SwungLean, HoverLean, RecoverShare);
                LungeShare = 1f - RecoverShare;
                IsBlowing = RecoverShare < 1f;
            }
        }

        private void TurnTo(Vector3 Point, float Seconds)
        {
            Vector3 Way = Point - Place;
            if (Math.Abs(Way.X) + Math.Abs(Way.Y) > .01f)
            {
                float WantedYaw = MathF.Atan2(Way.Y, Way.X);
                Yaw += MathHelper.WrapAngle(WantedYaw - Yaw) * Math.Min(1f, TurnRate * Seconds);
            }
        }

        private void LeanTo(float WantedLean, float Seconds)
        {
            Lean += (WantedLean - Lean) * Math.Min(1f, TurnRate * Seconds);
        }
    }
}
