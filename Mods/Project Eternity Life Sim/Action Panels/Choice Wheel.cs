using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A wheel of choices that stays open while a button of the pad is held: the stick aims at a slice, and letting go of the button chooses it. The first slice is at the top and
    // the others follow clockwise.
    public sealed class ChoiceWheel
    {
        public const int NoSlice = -1;
        // How far the stick is pushed before it aims at a slice.
        private const float AimLength = .55f;
        // A stick that is let go springs back a moment before the button does: the slice stays aimed at this long.
        private const double KeptAimSeconds = .15d;
        // How far into the next slice the stick goes before the aim follows it, as a share of a slice. An aim right between two slices then keeps to one.
        private const float EdgeShare = .1f;

        private readonly int SliceCount;
        // How long the button is held before the wheel shows, for a button that also does something else.
        private readonly double HiddenSeconds;
        private bool IsHeld;
        // The wheel was closed without a choice, or something else was chosen, until the button is let go.
        private bool IsGivenUp;
        private double SecondsHeld;
        private double SecondsSinceAim;
        private int AimedSlice;
        private int ChosenSlice;
        private Vector2 Stick;

        public ChoiceWheel(int SliceCount, double HiddenSeconds)
        {
            this.SliceCount = SliceCount;
            this.HiddenSeconds = HiddenSeconds;
            AimedSlice = NoSlice;
            ChosenSlice = NoSlice;
        }

        public void Update(WheelInput Input, double Seconds)
        {
            IsHeld = Input.IsHeld;
            ChosenSlice = NoSlice;
            if (!IsHeld)
            {
                if (!IsGivenUp)
                {
                    ChosenSlice = AimedSlice;
                }

                IsGivenUp = false;
                SecondsHeld = 0d;
                AimedSlice = NoSlice;
                Stick = Vector2.Zero;
                return;
            }

            if (IsGivenUp)
            {
                return;
            }

            SecondsHeld += Seconds;
            Stick = Input.Aim;
            if (Stick.Length() >= AimLength)
            {
                SecondsSinceAim = 0d;
                AimWithStick();
                return;
            }

            SecondsSinceAim += Seconds;
            if (SecondsSinceAim > KeptAimSeconds)
            {
                AimedSlice = NoSlice;
            }
        }

        private void AimWithStick()
        {
            // Counted in slices, from the top.
            float Turn = MathF.Atan2(Stick.X, Stick.Y) / MathHelper.TwoPi * SliceCount;
            if (AimedSlice != NoSlice)
            {
                float SlicesAway = MathF.Abs(MathF.IEEERemainder(Turn - AimedSlice, SliceCount));
                if (SlicesAway < .5f + EdgeShare)
                {
                    return;
                }
            }

            AimedSlice = (Convert.ToInt32(Turn) + SliceCount) % SliceCount;
        }

        // Closes the wheel until the button is let go, which then chooses nothing.
        public void GiveUp()
        {
            IsGivenUp = true;
            AimedSlice = NoSlice;
        }

        public bool IsShown()
        {
            return IsHeld && !IsGivenUp && (SecondsHeld >= HiddenSeconds || IsAiming());
        }

        public bool IsAiming()
        {
            return AimedSlice != NoSlice;
        }

        public int GetAimedSlice()
        {
            return AimedSlice;
        }

        // Only in the frame that lets go of the button over a slice.
        public bool HasChosenSlice()
        {
            return ChosenSlice != NoSlice;
        }

        public int GetChosenSlice()
        {
            return ChosenSlice;
        }

        public Vector2 GetStick()
        {
            return Stick;
        }
    }
}
