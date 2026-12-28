using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One motion of a body on a wall, from what it holds to what it holds next, or to the ground.
    public sealed class ClimbStep
    {
        public enum Endings { Holds, Stands, Falls }

        private const float EntrySeconds = .22f;

        public readonly ClimbClip Clip;
        public readonly Endings Ending;
        // Null when it doesn't hold the wall yet, or not anymore.
        public readonly ClimbHold Start;
        public readonly ClimbHold End;
        // Where the feet of the body are drawn, and which way it faces.
        private Vector3 StartPlace;
        private Vector3 EndPlace;
        private readonly float StartYaw;
        private readonly float EndYaw;
        // The way of its solid body, which goes around the wall instead of over its edge. One without places in between goes the way it is drawn.
        private Vector3 ClearStart;
        private Vector3 ClearEnd;
        private readonly List<ClimbPlace> ListClearPlace;
        // A motion that starts in the middle of its clip: how far from its way the body is then. It gets on it as its hands reach the wall.
        public float StartSeconds { get; private set; }
        private Vector3 EntryOffset;
        // How far out of the straight way between its places the body is drawn at the middle of it.
        private Vector3 Bow;

        public ClimbStep(ClimbClip Clip, Endings Ending, ClimbHold Start, ClimbHold End, Vector3 StartPlace, Vector3 EndPlace, float StartYaw, float EndYaw)
        {
            this.Clip = Clip;
            this.Ending = Ending;
            this.Start = Start;
            this.End = End;
            this.StartPlace = StartPlace;
            this.EndPlace = EndPlace;
            this.StartYaw = StartYaw;
            this.EndYaw = EndYaw;
            ListClearPlace = new List<ClimbPlace>();
        }

        public void SetClearWay(Vector3 ClearStart, Vector3 ClearEnd)
        {
            this.ClearStart = ClearStart;
            this.ClearEnd = ClearEnd;
        }

        // The next place on its way, and the moment of the clip it is there at.
        public void AddClearPlace(Vector3 Place, float Seconds)
        {
            ListClearPlace.Add(new ClimbPlace(Seconds, Place));
        }

        // Around a corner, instead of through it.
        public void SetBow(Vector3 Bow)
        {
            this.Bow = Bow;
        }

        public Vector3 GetPlace(float ClipSeconds)
        {
            ClimbMoment Moment = Clip.GetMoment(ClipSeconds);
            Vector3 Place = GetPlaceBetween(StartPlace, EndPlace, Moment) + Bow * (4f * Moment.LevelShare * (1f - Moment.LevelShare));
            return Place + EntryOffset * (1f - GetEntryShare(ClipSeconds));
        }

        // From that moment of the clip, with the body at that place.
        public void StartAt(float StartSeconds, Vector3 BodyPlace)
        {
            this.StartSeconds = StartSeconds;
            EntryOffset = BodyPlace - GetPlace(StartSeconds);
        }

        // How far its hands are on their way to the wall, from 0 to 1, in a motion that starts away from it.
        public float GetEntryShare(float ClipSeconds)
        {
            if (StartSeconds <= 0f)
            {
                return 1f;
            }

            return MathHelper.SmoothStep(0f, 1f, Math.Min(1f, (ClipSeconds - StartSeconds) / EntrySeconds));
        }

        public float GetYaw(float ClipSeconds)
        {
            return StartYaw + MathHelper.WrapAngle(EndYaw - StartYaw) * Clip.GetMoment(ClipSeconds).TurnShare;
        }

        public Vector3 GetClearPlace(float ClipSeconds)
        {
            if (ListClearPlace.Count == 0)
            {
                return GetPlaceBetween(ClearStart, ClearEnd, Clip.GetMoment(ClipSeconds));
            }

            float PreviousSeconds = 0f;
            Vector3 PreviousPlace = ClearStart;
            foreach (ClimbPlace NextPlace in ListClearPlace)
            {
                if (ClipSeconds < NextPlace.Seconds)
                {
                    return Vector3.Lerp(PreviousPlace, NextPlace.Place, MathHelper.SmoothStep(0f, 1f, (ClipSeconds - PreviousSeconds) / (NextPlace.Seconds - PreviousSeconds)));
                }

                PreviousSeconds = NextPlace.Seconds;
                PreviousPlace = NextPlace.Place;
            }

            return Vector3.Lerp(PreviousPlace, ClearEnd, MathHelper.SmoothStep(0f, 1f, Math.Min(1f, (ClipSeconds - PreviousSeconds) / (Clip.Seconds - PreviousSeconds))));
        }

        // The holds are moved on their own.
        public void Rebase(Vector3 Offset)
        {
            StartPlace += Offset;
            EndPlace += Offset;
            ClearStart += Offset;
            ClearEnd += Offset;
            foreach (ClimbPlace PassedPlace in ListClearPlace)
            {
                PassedPlace.Place += Offset;
            }
        }

        private static Vector3 GetPlaceBetween(Vector3 From, Vector3 To, ClimbMoment Moment)
        {
            Vector3 Way = To - From;
            return From + new Vector3(Way.X * Moment.LevelShare, Way.Y * Moment.LevelShare, Way.Z * Moment.UpShare);
        }
    }
}
