using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Where a player's piece is drawn from the middle of its land, and at what size.
    /// It moves to a new offset in a third of a second and its size follows: down to 80% toward a corner, back to full size toward the middle.</summary>
    public sealed class GamePieceOffset
    {
        private const double MovementTime = 20d / 60d;
        private const float CornerScale = 0.8f;

        // One size per twentieth of the movement. A corner reads it backward, the middle reads it forward.
        private static readonly List<float> ListMovementScale = new List<float>() { 0.8f, 0.81f, 0.82f, 0.83f, 0.84f, 0.85f, 0.86f, 0.87f, 0.88f, 0.89f, 0.9f, 0.91f, 0.92f, 0.93f, 0.94f, 0.95f, 0.96f, 0.97f, 0.98f, 0.99f };

        private Vector3 StartOffset;
        public Vector3 NextOffset;
        public Vector3 CurrentOffset;
        public float Scale;
        private bool InCorner;
        private double ElapsedSeconds;

        public GamePieceOffset(Vector3 Offset, bool InCorner)
        {
            StartOffset = Offset;
            NextOffset = Offset;
            this.CurrentOffset = Offset;
            this.InCorner = InCorner;
            Scale = 1f;

            if (InCorner)
            {
                Scale = CornerScale;
            }

            ElapsedSeconds = MovementTime;
        }

        public void ReadyNextOffsetChange(Vector3 NextOffset, bool InCorner)
        {
            StartOffset = CurrentOffset;//Start from where the piece is drawn: which would be the previous NextOffset unless the previous movement has not finished yet so it's CurrentOffset
            this.NextOffset = NextOffset;
            this.InCorner = InCorner;
            ElapsedSeconds = 0;
        }

        /// <summary>The offset moves in a straight line for a third of a second. The scale follows the table toward 80% for a corner and toward full size otherwise.</summary>
        public void UpdateDisplayPosition(GameTime GameTime)
        {
            if (ElapsedSeconds >= MovementTime)
            {
                return;
            }

            ElapsedSeconds = Math.Min(MovementTime, ElapsedSeconds + GameTime.ElapsedGameTime.TotalSeconds);
            double MovementProgress = ElapsedSeconds / MovementTime;
            CurrentOffset = Vector3.Lerp(StartOffset, NextOffset, Convert.ToSingle(MovementProgress));

            int LastScaleIndex = ListMovementScale.Count - 1;
            int ScaleIndex = Math.Min(LastScaleIndex, Convert.ToInt32(Math.Floor(MovementProgress * ListMovementScale.Count)));

            if (InCorner)
            {
                Scale = Math.Min(Scale, ListMovementScale[LastScaleIndex - ScaleIndex]);
                if (ScaleIndex == LastScaleIndex)
                {
                    Scale = CornerScale;
                }
            }
            else
            {
                Scale = Math.Max(Scale, ListMovementScale[ScaleIndex]);
                if (ScaleIndex == LastScaleIndex)
                {
                    Scale = 1f;
                }
            }
        }
    }
}
