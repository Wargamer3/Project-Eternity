using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A sling or a bola hangs from a hand by its cords and swings after the hand. Its model goes along the thumb, as every weapon, so it is turned toward its weight.
    // The Sling Shot clip whirls it over the head: its times are the ones of Tools/Blender/create_ranged_strikes.py.
    public sealed class HangingWeaponMotion
    {
        // From the hand to the weight, in metres of the model.
        private const float CordMeters = .5f;
        private const float GravityMeters = 9.81f;
        // How fast the air stops the weight and how fast its swing under the hand dies, as shares of their speeds each second.
        private const float AirDrag = .8f;
        private const float SwingDrag = 4f;
        private const float FloorDrag = 20f;
        private const float StepSeconds = 1f / 240f;
        private const float LongestSeconds = .1f;
        // A hand that goes farther than this between two images was moved, as by a door or a spell.
        private const float FarthestHandMeters = 1.2f;
        private const float GroundMeters = .05f;
        private const float WhirlStartSeconds = .18f;
        private const float WhirlTakenSeconds = .34f;

        // Where the weight is in the whirl: the seconds in the clip, the turn around the hand from behind the body, by the side of that hand, and the height over it, in degrees.
        private static readonly float[] ArrayWhirlSeconds = { .18f, .34f, .70f, .98f, 1.03f, 1.10f };
        private static readonly float[] ArrayWhirlTurn = { -120f, -50f, 320f, 712f, 720f, 720f };
        private static readonly float[] ArrayWhirlRise = { -80f, -45f, -10f, -2f, 25f, 100f };

        private readonly PlayerCharacter Owner;
        private readonly bool IsInLeftHand;
        private WeaponVisual HungVisual;
        private Vector3 HandAbsolute;
        // From the hand to the weight, and the speed of the weight, in world units.
        private Vector3 Cord;
        private Vector3 Speed;
        private float WaitingSeconds;
        private float ClipSeconds;

        public HangingWeaponMotion(PlayerCharacter Owner, bool IsInLeftHand)
        {
            this.Owner = Owner;
            this.IsInLeftHand = IsInLeftHand;
        }

        public void Advance(float Seconds)
        {
            WaitingSeconds = Math.Min(WaitingSeconds + Seconds, LongestSeconds);
        }

        // Turns the weapon from where the hand would hold a stiff one to where it hangs. Held: that place, in the render frame of the body.
        public Matrix GetAttachment(WeaponVisual Visual, Matrix Held)
        {
            float MeterUnits = Held.Up.Length();
            float Length = CordMeters * MeterUnits;
            Vector3 NextHand = WorldAnchor.Absolute(Held.Translation);
            Vector3 HandTravel = NextHand - HandAbsolute;
            float PreviousClipSeconds = ClipSeconds;
            ClipSeconds = Owner.Animation.GetWhirlSeconds(IsInLeftHand);
            if (HungVisual != Visual || HandTravel.Length() > FarthestHandMeters * MeterUnits)
            {
                HungVisual = Visual;
                Cord = Vector3.Down * Length;
                Speed = Vector3.Zero;
                WaitingSeconds = 0f;
            }
            else if (WaitingSeconds > 0f)
            {
                int StepCount = Math.Max(1, Convert.ToInt32(WaitingSeconds / StepSeconds));
                float StepShare = 1f / StepCount;
                float Seconds = WaitingSeconds * StepShare;
                float FloorHeight = Owner.WorldMatrix.Translation.Y + GroundMeters * MeterUnits - Held.Translation.Y;
                for (int S = 1; S <= StepCount; S++)
                {
                    float WhirlSeconds = ClipSeconds;
                    if (PreviousClipSeconds < ClipSeconds)
                    {
                        WhirlSeconds = MathHelper.Lerp(PreviousClipSeconds, ClipSeconds, S * StepShare);
                    }

                    Swing(HandTravel * StepShare, Seconds, Length, FloorHeight, WhirlSeconds);
                }

                WaitingSeconds = 0f;
            }

            HandAbsolute = NextHand;
            return Hang(Held, MeterUnits);
        }

        // True when the last weapon drawn hanging from the hand is this one.
        public bool IsShowing(WeaponVisual Visual)
        {
            return HungVisual == Visual;
        }

        // Where the weight was last drawn, in the render frame of the body.
        public Vector3 GetWeight()
        {
            return WorldAnchor.Render(HandAbsolute + Cord);
        }

        private void Swing(Vector3 HandTravel, float Seconds, float Length, float FloorHeight, float WhirlSeconds)
        {
            Vector3 Previous = Cord;
            Speed += Vector3.Down * (GravityMeters * PracticeMath.UnitsPerMeter * Seconds);
            Speed *= MathF.Exp(-AirDrag * Seconds);
            Vector3 HandSpeed = HandTravel / Seconds;
            Speed = HandSpeed + (Speed - HandSpeed) * MathF.Exp(-SwingDrag * Seconds);
            // The weight stays where its speed takes it while the hand goes on, and the cords bring it back to their length.
            Cord = SetLength(Cord + Speed * Seconds - HandTravel, Length, Previous);
            Speed = (Cord - Previous + HandTravel) / Seconds;
            if (Cord.Y < FloorHeight && FloorHeight < 0f)
            {
                Cord = LayOnFloor(Cord, Length, FloorHeight);
                Speed *= MathF.Exp(-FloorDrag * Seconds);
                Speed.Y = Math.Max(0f, Speed.Y);
            }

            if (WhirlSeconds > WhirlStartSeconds && WhirlSeconds < ArrayWhirlSeconds[ArrayWhirlSeconds.Length - 1])
            {
                float Taken = Math.Min(1f, (WhirlSeconds - WhirlStartSeconds) / (WhirlTakenSeconds - WhirlStartSeconds));
                Cord = SetLength(Vector3.Lerp(Cord, GetWhirl(WhirlSeconds) * Length, Taken * Taken), Length, Previous);
                Speed = (Cord - Previous + HandTravel) / Seconds;
            }
        }

        private static Vector3 SetLength(Vector3 Wanted, float Length, Vector3 Previous)
        {
            float WantedLength = Wanted.Length();
            if (WantedLength < Length * .01f)
            {
                return Previous;
            }

            return Wanted * (Length / WantedLength);
        }

        // A weight lower than the ground lies on it, as far from the hand as its cords let it.
        private static Vector3 LayOnFloor(Vector3 Hanging, float Length, float FloorHeight)
        {
            Vector3 Flat = new Vector3(Hanging.X, 0f, Hanging.Z);
            float FlatLength = Flat.Length();
            if (FlatLength < Length * .001f)
            {
                Flat = Vector3.UnitX;
                FlatLength = 1f;
            }

            float Reach = MathF.Sqrt(Math.Max(0f, Length * Length - FloorHeight * FloorHeight));
            return Flat * (Reach / FlatLength) + Vector3.Up * FloorHeight;
        }

        // The way from the hand to the weight at this moment of the clip.
        private Vector3 GetWhirl(float Seconds)
        {
            int Next = 1;
            while (Next < ArrayWhirlSeconds.Length - 1 && ArrayWhirlSeconds[Next] < Seconds)
            {
                Next++;
            }

            float Share = MathHelper.Clamp((Seconds - ArrayWhirlSeconds[Next - 1]) / (ArrayWhirlSeconds[Next] - ArrayWhirlSeconds[Next - 1]), 0f, 1f);
            float Turn = MathHelper.ToRadians(MathHelper.Lerp(ArrayWhirlTurn[Next - 1], ArrayWhirlTurn[Next], Share));
            float Rise = MathHelper.ToRadians(MathHelper.Lerp(ArrayWhirlRise[Next - 1], ArrayWhirlRise[Next], Share));
            if (IsInLeftHand)
            {
                Turn = -Turn;
            }

            Vector3 Left = Owner.Animation.GetBonePosition("LeftShoulder") - Owner.Animation.GetBonePosition("RightShoulder");
            Left.Y = 0f;
            Left.Normalize();
            Vector3 Ahead = Vector3.Cross(Left, Vector3.Up);
            Vector3 Flat = Left * -MathF.Sin(Turn) - Ahead * MathF.Cos(Turn);
            return Flat * MathF.Cos(Rise) + Vector3.Up * MathF.Sin(Rise);
        }

        private Matrix Hang(Matrix Held, float MeterUnits)
        {
            Vector3 Up = Vector3.Normalize(Cord);
            Vector3 Right = Held.Right - Up * Vector3.Dot(Held.Right, Up);
            if (Right.LengthSquared() < MeterUnits * MeterUnits * .01f)
            {
                Right = Held.Backward - Up * Vector3.Dot(Held.Backward, Up);
            }

            Right.Normalize();
            Matrix Hung = Matrix.Identity;
            Hung.Right = Right * MeterUnits;
            Hung.Up = Up * MeterUnits;
            Hung.Backward = Vector3.Cross(Right, Up) * MeterUnits;
            Hung.Translation = Held.Translation;
            return Hung;
        }
    }
}
