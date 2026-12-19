using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class GamePieceOffset
    {
        private const double MovementTime = 20d / 60d;
        private const float CornerScale = 0.8f;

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
            StartOffset = CurrentOffset;
            this.NextOffset = NextOffset;
            this.InCorner = InCorner;
            ElapsedSeconds = 0;
        }

        public void UpdateDisplayPosition(GameTime gameTime)
        {
            if (ElapsedSeconds >= MovementTime)
            {
                return;
            }

            ElapsedSeconds = Math.Min(MovementTime, ElapsedSeconds + gameTime.ElapsedGameTime.TotalSeconds);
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
