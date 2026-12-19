using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One record of an action sequence's move or texture animation queue (ACT_SEQ): where to stand or move to and over how many frames, how
    /// to turn and how fast, when to trigger the motion or texture animation queue, or a texture animation to show or hide.
    /// </summary>
    public class DungeonActionStep
    {
        public enum Operations
        {
            SetPosition, SetRotation, Move, RotateReference, RotateAngle, RotateMovement, ClearRotation, WaitRotation, DelayRotation, TriggerMotion,
            TriggerAnimation, Animation
        }

        public readonly Operations Operation;

        /// <summary>
        /// The place, the turn or the point to face.
        /// </summary>
        public readonly Vector3 Vector;

        /// <summary>
        /// The turn's step a frame, in radians.
        /// </summary>
        public readonly float Speed;

        /// <summary>
        /// The frames a move takes, a trigger or a turn waits, or a texture animation shows.
        /// </summary>
        public readonly int Duration;

        /// <summary>
        /// A texture animation's number (-1 with IsEnabled off clears them all), whether it shows, and whether it goes once Duration ends.
        /// </summary>
        public readonly int Animation;
        public readonly bool IsEnabled;
        public readonly bool DisablesAfter;

        public DungeonActionStep(Operations Operation, Vector3 Vector, float Speed, int Duration)
        {
            this.Operation = Operation;
            this.Vector = Vector;
            this.Speed = Speed;
            this.Duration = Duration;
            Animation = 0;
            IsEnabled = false;
            DisablesAfter = false;
        }

        public DungeonActionStep(int Animation, bool IsEnabled, int Duration, bool DisablesAfter)
        {
            Operation = Operations.Animation;
            Vector = Vector3.Zero;
            Speed = 0f;
            this.Duration = Duration;
            this.Animation = Animation;
            this.IsEnabled = IsEnabled;
            this.DisablesAfter = DisablesAfter;
        }
    }
}
