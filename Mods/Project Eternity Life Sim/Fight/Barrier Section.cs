using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// One straight section of a spell's barrier, in the frame of its barrier, with its own Hit Points: an upright box from one end of its foot to the other, or a
    /// flat strip lying between its two ends, as a bridge, in steps when one end is higher than the other, as stairs, or as the roof of a cage.
    /// A destroyed section no longer stands: it stops nothing.
    /// </summary>
    public sealed class BarrierSection
    {
        public enum Orientations : byte { Upright, Flat }

        // The highest a step of a flat section rises over the one before it: a creature walks up it as up stairs.
        private const float MaxStepRiseFeet = .5f;
        // How far above the top of a flat section a creature still stands on it.
        private const float StandingClearanceFeet = 1f;

        public readonly Vector3 Start;
        public readonly Vector3 End;
        public readonly Orientations Orientation;
        public readonly float ThicknessUnits;
        // How high an upright section stands, or how wide a flat one lies across.
        public readonly float SpanUnits;
        public readonly int MaxHitPoints;
        public int HitPoints;
        // The Hardness a spell took from the section, as one that loosens the bonds of stone.
        public int HardnessReduction;
        public bool IsDestroyed;
        // A destroyed section leaves what its barrier's form says, as rubble, unless the damage that destroyed it leaves nothing, as fire that melts ice.
        public bool LeavesLeftover;

        public BarrierSection(Vector3 Start, Vector3 End, Orientations Orientation, float ThicknessUnits, float SpanUnits, int MaxHitPoints)
        {
            this.Start = Start;
            this.End = End;
            this.Orientation = Orientation;
            this.ThicknessUnits = ThicknessUnits;
            this.SpanUnits = SpanUnits;
            this.MaxHitPoints = MaxHitPoints;
            HitPoints = MaxHitPoints;
        }

        // The middle of the foot of a flat section as thick as it is high, as a cube of stone.
        public Vector3 GetBlockFoot()
        {
            return (Start + End) * .5f - new Vector3(0f, 0f, ThicknessUnits);
        }

        // The same section somewhere else, as damaged and as weakened.
        public BarrierSection CreateMoved(Vector3 Offset)
        {
            BarrierSection MovedSection = new BarrierSection(Start + Offset, End + Offset, Orientation, ThicknessUnits, SpanUnits, MaxHitPoints);
            MovedSection.HitPoints = HitPoints;
            MovedSection.HardnessReduction = HardnessReduction;
            MovedSection.IsDestroyed = IsDestroyed;
            MovedSection.LeavesLeftover = LeavesLeftover;
            return MovedSection;
        }

        /// <summary>
        /// The boxes the section is made of. An upright section is one box, its width along the barrier, its length across it, from the lower of its two ends upward.
        /// A flat one is a row of steps as thick as the section and as wide as its span, each with its top at the higher of its two ends.
        /// </summary>
        public List<BoxVolume> GetBoxes()
        {
            List<BoxVolume> ListBox = new List<BoxVolume>();
            Vector3 Along = End - Start;
            float Angle = (float)Math.Atan2(Along.Y, Along.X);
            if (Orientation == Orientations.Upright)
            {
                ListBox.Add(CreateBox(Start, End, Math.Min(Start.Z, End.Z), SpanUnits, ThicknessUnits, Angle));
                return ListBox;
            }

            int StepCount = Math.Max(1, (int)Math.Ceiling(Math.Abs(Along.Z) / PracticeMath.ToUnits(MaxStepRiseFeet) - .001f));
            for (int S = 0; S < StepCount; S++)
            {
                Vector3 StepStart = Start + Along * ((float)S / StepCount);
                Vector3 StepEnd = Start + Along * ((float)(S + 1) / StepCount);
                float Top = Math.Max(StepStart.Z, StepEnd.Z);
                ListBox.Add(CreateBox(StepStart, StepEnd, Top - ThicknessUnits, ThicknessUnits, SpanUnits, Angle));
            }

            return ListBox;
        }

        // A box from one end of its foot to the other at the given bottom, as high as given and as wide across.
        private static BoxVolume CreateBox(Vector3 From, Vector3 To, float Bottom, float Height, float Across, float Angle)
        {
            BoxVolume Box = new BoxVolume();
            Box.Position = new Vector3((From.X + To.X) * .5f, (From.Y + To.Y) * .5f, Bottom);
            Box.Width = new Vector2(To.X - From.X, To.Y - From.Y).Length();
            Box.Length = Across;
            Box.Height = Height;
            Box.Angle = Angle;
            return Box;
        }

        // The middle of its base.
        public Vector3 GetFoot()
        {
            Vector3 Middle = (Start + End) * .5f;
            Middle.Z = Math.Min(Start.Z, End.Z);
            return Middle;
        }

        // The middle of the section: halfway up an upright one, the middle of the top of a flat one. Where an attack against it aims.
        public Vector3 GetCenter()
        {
            Vector3 Middle = (Start + End) * .5f;
            if (Orientation == Orientations.Upright)
            {
                return new Vector3(Middle.X, Middle.Y, Math.Min(Start.Z, End.Z) + SpanUnits * .5f);
            }

            return new Vector3(Middle.X, Middle.Y, Math.Max(Start.Z, End.Z) - ThicknessUnits * .5f);
        }

        // True when the segment between the two points, in the frame of the barrier, passes through the section.
        public bool IsCrossedBy(Vector3 From, Vector3 To)
        {
            return GetEntryShare(From, To) <= 1f;
        }

        // The share of the segment between the two points, in the frame of the barrier, at which it enters the section, from 0 at its start to 1 at its end.
        // float.MaxValue when it doesn't pass through it.
        public float GetEntryShare(Vector3 From, Vector3 To)
        {
            float Nearest = float.MaxValue;
            foreach (BoxVolume Box in GetBoxes())
            {
                float Enter;
                if (ClipSegment(Box, From, To, out Enter) && Enter < Nearest)
                {
                    Nearest = Enter;
                }
            }

            return Nearest;
        }

        // True when the segment passes through the box; Enter is the share of the segment at which it enters it.
        private static bool ClipSegment(BoxVolume Box, Vector3 From, Vector3 To, out float Enter)
        {
            float FromAlong;
            float FromAcross;
            float ToAlong;
            float ToAcross;
            Box.MapToLocal(From.X, From.Y, out FromAlong, out FromAcross);
            Box.MapToLocal(To.X, To.Y, out ToAlong, out ToAcross);
            Enter = 0f;
            float Leave = 1f;
            if (!ClipAxis(FromAlong, ToAlong - FromAlong, -Box.Width * .5f, Box.Width * .5f, ref Enter, ref Leave))
            {
                return false;
            }

            if (!ClipAxis(FromAcross, ToAcross - FromAcross, -Box.Length * .5f, Box.Length * .5f, ref Enter, ref Leave))
            {
                return false;
            }

            return ClipAxis(From.Z - Box.Position.Z, To.Z - From.Z, 0f, Box.Height, ref Enter, ref Leave);
        }

        // Narrows the part of a segment that lies between the two bounds along one axis. False when no part of it does.
        private static bool ClipAxis(float Origin, float Step, float Low, float High, ref float Enter, ref float Leave)
        {
            if (Math.Abs(Step) < .0001f)
            {
                return Origin >= Low && Origin <= High;
            }

            float First = (Low - Origin) / Step;
            float Second = (High - Origin) / Step;
            if (First > Second)
            {
                float Swapped = First;
                First = Second;
                Second = Swapped;
            }

            Enter = Math.Max(Enter, First);
            Leave = Math.Min(Leave, Second);
            return Enter <= Leave;
        }

        /// <summary>
        /// How far the feet of a creature at the point, in the frame of the barrier, stand from the section along the ground. 0 on its foot or under it.
        /// A flat section counts only for a creature whose body reaches it: one standing on it or one it passes through, not one far below or above it.
        /// </summary>
        public float GetGroundDistance(Vector3 Point)
        {
            float Nearest = float.MaxValue;
            foreach (BoxVolume Box in GetBoxes())
            {
                if (Orientation == Orientations.Flat && (Point.Z > Box.Position.Z + Box.Height + PracticeMath.ToUnits(StandingClearanceFeet)
                    || Point.Z + PhysicsManager.CharacterLength < Box.Position.Z))
                {
                    continue;
                }

                float Along;
                float Across;
                Box.MapToLocal(Point.X, Point.Y, out Along, out Across);
                float OutsideAlong = Math.Max(0f, Math.Abs(Along) - Box.Width * .5f);
                float OutsideAcross = Math.Max(0f, Math.Abs(Across) - Box.Length * .5f);
                Nearest = Math.Min(Nearest, (float)Math.Sqrt(OutsideAlong * OutsideAlong + OutsideAcross * OutsideAcross));
            }

            return Nearest;
        }
    }
}
