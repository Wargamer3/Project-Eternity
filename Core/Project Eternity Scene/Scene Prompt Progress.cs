using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// How far the player is with what a scene asks: presses, a button held, turns of the stick or circles of the mouse, or a quick move of either.
    /// </summary>
    public sealed class ScenePromptProgress
    {
        // Under this length the stick rests, and over the other one it is pushed all the way.
        public const float RestingStick = 0.35f;
        private const float PushedStick = 0.8f;
        // How far the mouse goes before its direction is known, then for a quick move, on the reference canvas. A mouse that rests that long starts another move.
        private const float MouseStep = 12;
        private const float SwipeLength = 150;
        private const int RestingFrames = 6;
        // A turn is followed by small steps: a direction that jumps farther isn't a turn.
        private const float LargestStep = 2.4f;
        // How far from the asked direction a quick move can be: the cosine of 45 degrees.
        private const float SwipePrecision = 0.7f;

        public readonly SceneButtonPrompt Prompt;
        public int PressCount { get; private set; }
        private double HeldFrames;
        // In radians, clockwise.
        private float TurnedAngle;
        private Vector2 StickDirection;
        private Vector2 MouseDirection;
        private Vector2 MouseStroke;
        private int StillFrames;
        private bool StickRested;
        private bool HasSwiped;

        public ScenePromptProgress(SceneButtonPrompt Prompt)
        {
            this.Prompt = Prompt;
        }

        /// <summary>
        /// Counts what the player does during some frames of the scene. Returns whether it is one more press of the right button.
        /// </summary>
        public bool Follow(ScenePromptInput Input, double ElapsedFrames)
        {
            switch (Prompt.Action)
            {
                case SceneButtonPrompt.Actions.Hold:
                    FollowHeldButton(Input, ElapsedFrames);
                    return false;

                case SceneButtonPrompt.Actions.Rotate:
                    FollowTurn(Input);
                    return false;

                case SceneButtonPrompt.Actions.Swipe:
                    FollowSwipe(Input);
                    return false;

                default:
                    return FollowPress(Input);
            }
        }

        public void Press()
        {
            PressCount++;
        }

        /// <summary>
        /// Does the rest of what is asked at once, for an editor.
        /// </summary>
        public void Complete()
        {
            PressCount = Prompt.PressCount;
            HeldFrames = Prompt.HoldFrames;
            TurnedAngle = GetAskedAngle();
            HasSwiped = true;
        }

        public bool IsDone()
        {
            return GetShare() >= 1;
        }

        /// <summary>
        /// The share of what is asked that is done, from 0 to 1.
        /// </summary>
        public float GetShare()
        {
            switch (Prompt.Action)
            {
                case SceneButtonPrompt.Actions.Hold:
                    return Convert.ToSingle(Math.Min(HeldFrames / Prompt.HoldFrames, 1));

                case SceneButtonPrompt.Actions.Rotate:
                    return MathHelper.Clamp(TurnedAngle / GetAskedAngle(), 0, 1);

                case SceneButtonPrompt.Actions.Swipe:
                    if (HasSwiped)
                    {
                        return 1;
                    }

                    return 0;

                default:
                    return Math.Min(PressCount / Convert.ToSingle(Prompt.PressCount), 1);
            }
        }

        // With a second button both have to be down: the press is that of the last one.
        private bool FollowPress(ScenePromptInput Input)
        {
            bool IsPressed = Input.SetPressedButton.Contains(Prompt.Button);
            if (Prompt.UsesSecondButton)
            {
                IsPressed = (IsPressed || Input.SetPressedButton.Contains(Prompt.SecondButton)) && AreHeld(Input);
            }

            if (IsPressed)
            {
                Press();
            }

            return IsPressed;
        }

        private bool AreHeld(ScenePromptInput Input)
        {
            return Input.SetHeldButton.Contains(Prompt.Button) && (!Prompt.UsesSecondButton || Input.SetHeldButton.Contains(Prompt.SecondButton));
        }

        // Letting go starts over.
        private void FollowHeldButton(ScenePromptInput Input, double ElapsedFrames)
        {
            if (AreHeld(Input))
            {
                HeldFrames += ElapsedFrames;
            }
            else
            {
                HeldFrames = 0;
            }
        }

        private void FollowTurn(ScenePromptInput Input)
        {
            Vector2 Direction = Input.GetDirection();
            if (Direction.Length() > RestingStick)
            {
                AddTurn(ref StickDirection, Direction);
            }
            else
            {
                StickDirection = Vector2.Zero;
            }

            // The way the mouse goes turns once for each circle, wherever its middle is.
            MouseStroke += Input.MouseMove;
            if (MouseStroke.Length() >= MouseStep)
            {
                AddTurn(ref MouseDirection, MouseStroke);
                MouseStroke = Vector2.Zero;
            }
        }

        private void AddTurn(ref Vector2 LastDirection, Vector2 Direction)
        {
            if (LastDirection != Vector2.Zero)
            {
                float Step = MathF.Atan2(LastDirection.X * Direction.Y - LastDirection.Y * Direction.X, Vector2.Dot(LastDirection, Direction));
                if (Math.Abs(Step) <= LargestStep)
                {
                    TurnedAngle += Step;
                    KeepAskedWay();
                }
            }

            LastDirection = Direction;
        }

        // Turning the wrong way undoes what was done, but no more. When both are right, the angle counts from the way the player chose.
        private void KeepAskedWay()
        {
            if (Prompt.TurnDirection == SceneButtonPrompt.TurnDirections.Clockwise)
            {
                TurnedAngle = Math.Max(0, TurnedAngle);
            }
            else if (Prompt.TurnDirection == SceneButtonPrompt.TurnDirections.CounterClockwise)
            {
                TurnedAngle = Math.Min(0, TurnedAngle);
            }
        }

        private float GetAskedAngle()
        {
            float AskedAngle = Prompt.Turns * MathHelper.TwoPi;
            bool TurnsBack = Prompt.TurnDirection == SceneButtonPrompt.TurnDirections.Either && TurnedAngle < 0;
            if (Prompt.TurnDirection == SceneButtonPrompt.TurnDirections.CounterClockwise || TurnsBack)
            {
                return -AskedAngle;
            }

            return AskedAngle;
        }

        private void FollowSwipe(ScenePromptInput Input)
        {
            Vector2 Direction = Input.GetDirection();
            if (Direction.Length() < RestingStick)
            {
                StickRested = true;
            }
            else if (Direction.Length() >= PushedStick && StickRested)
            {
                HasSwiped |= IsAskedWay(Direction);
                StickRested = false;
            }

            FollowMouseSwipe(Input.MouseMove);
        }

        private void FollowMouseSwipe(Vector2 MouseMove)
        {
            if (MouseMove == Vector2.Zero)
            {
                StillFrames++;
            }
            else
            {
                StillFrames = 0;
            }

            MouseStroke += MouseMove;
            if (StillFrames >= RestingFrames)
            {
                MouseStroke = Vector2.Zero;
            }

            if (MouseStroke.Length() >= SwipeLength)
            {
                HasSwiped |= IsAskedWay(MouseStroke);
                MouseStroke = Vector2.Zero;
            }
        }

        private bool IsAskedWay(Vector2 Direction)
        {
            return Prompt.SwipeDirection == SceneButtonPrompt.SwipeDirections.Any || Vector2.Dot(Vector2.Normalize(Direction), Prompt.GetSwipeVector()) >= SwipePrecision;
        }
    }
}
