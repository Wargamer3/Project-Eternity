using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CStealItem: the items a Steal weapon took from monsters, flying to Toan as the dungeon's kara model. Each rises 12 over 45 ticks while it
    /// already drifts toward Toan, then heads for him ever faster; once within 5 it waits to be taken. The game aims 15 above the floor's origin,
    /// not above Toan, and spins every item about X by a tenth of a turn each tick.
    /// </summary>
    public class DungeonStolenItems
    {
        public enum FlightStates { None, Rising, Homing, Arrived }

        public const int MaximumItemCount = 8;

        private const float StartSpeed = 0.5f;
        private const float RiseAcceleration = 0.05f;
        private const float RiseHeight = 12f;
        private const float RisePhaseStep = 0.034906585f;
        private const float HomeAcceleration = 0.02f;
        private const float ArrivalDistance = 5f;
        private const float TargetHeight = 15f;
        private const float SpinStep = 0.31415927f;

        public readonly FlightStates[] ArrayState;
        public readonly Vector3[] ArrayPosition;
        private readonly float[] ArrayBaseHeight;
        private readonly float[] ArraySpeed;
        private readonly float[] ArrayPhase;
        private readonly string[] ArrayItemName;
        public float Spin;

        public DungeonStolenItems()
        {
            ArrayState = new FlightStates[MaximumItemCount];
            ArrayPosition = new Vector3[MaximumItemCount];
            ArrayBaseHeight = new float[MaximumItemCount];
            ArraySpeed = new float[MaximumItemCount];
            ArrayPhase = new float[MaximumItemCount];
            ArrayItemName = new string[MaximumItemCount];
            Clear();
        }

        public void Clear()
        {
            for (int I = 0; I < MaximumItemCount; ++I)
            {
                ArrayState[I] = FlightStates.None;
                ArrayItemName[I] = string.Empty;
            }

            Spin = 0f;
        }

        /// <summary>
        /// An item starts its flight from Position in the first free slot; with all eight flying, it is lost.
        /// </summary>
        public void Add(Vector3 Position, string ItemName)
        {
            for (int I = 0; I < MaximumItemCount; ++I)
            {
                if (ArrayState[I] != FlightStates.None)
                {
                    continue;
                }

                ArrayPosition[I] = Position;
                ArrayBaseHeight[I] = Position.Y;
                ArrayState[I] = FlightStates.Rising;
                ArraySpeed[I] = StartSpeed;
                ArrayPhase[I] = 0f;
                ArrayItemName[I] = ItemName;
                Spin = 0f;
                return;
            }
        }

        public void Update(Vector3 PlayerPosition)
        {
            Vector3 Target = new Vector3(PlayerPosition.X, TargetHeight, PlayerPosition.Z);

            Spin += SpinStep;
            if (Spin >= MathHelper.TwoPi)
            {
                Spin -= MathHelper.TwoPi;
            }

            for (int I = 0; I < MaximumItemCount; ++I)
            {
                switch (ArrayState[I])
                {
                    case FlightStates.Rising:
                        ArraySpeed[I] += RiseAcceleration;
                        ArrayPosition[I].Y = ArrayBaseHeight[I] + RiseHeight * (float)Math.Sin(ArrayPhase[I]);
                        ArrayPhase[I] += RisePhaseStep;
                        MoveToward(I, Target);
                        if (ArrayPhase[I] >= MathHelper.PiOver2)
                        {
                            ArrayState[I] = FlightStates.Homing;
                        }
                        break;

                    case FlightStates.Homing:
                        if (Vector3.Distance(Target, ArrayPosition[I]) <= ArrivalDistance)
                        {
                            ArrayState[I] = FlightStates.Arrived;
                            break;
                        }

                        ArraySpeed[I] += HomeAcceleration;
                        MoveToward(I, Target);
                        break;
                }
            }
        }

        /// <summary>
        /// checkEvent: the first item that reached Toan, which leaves the flight, or empty when none has arrived.
        /// </summary>
        public string TakeArrivedItem()
        {
            for (int I = 0; I < MaximumItemCount; ++I)
            {
                if (ArrayState[I] == FlightStates.Arrived)
                {
                    ArrayState[I] = FlightStates.None;
                    return ArrayItemName[I];
                }
            }

            return string.Empty;
        }

        private void MoveToward(int Index, Vector3 Target)
        {
            Vector3 Direction = Target - ArrayPosition[Index];
            if (Direction.LengthSquared() > 0f)
            {
                Direction.Normalize();
            }

            ArrayPosition[Index] += Direction * ArraySpeed[Index];
        }
    }
}
