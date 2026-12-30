using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// What the face of a character shows at one moment. On its way from one expression to another, or from one sound to the next, a face has a part of both: the parts of the
    /// expressions add up to 1, and so do those of the sounds. A game moves its faces with the shapes they have for it.
    /// </summary>
    public sealed class SceneFacePose
    {
        public enum MouthSounds
        {
            // Nothing is said: the mouth is that of the expression.
            Silence,
            A,
            E,
            I,
            O,
            U,
            // The U of "put".
            ShortU,
            // K, G and T.
            K,
            // S and Z.
            S,
            H,
            // M, B and P, which close the lips.
            M,
            Y,
            R,
            // D and CH.
            D,
            // N and SH.
            N,
            // The lips almost closed, at the end of a word.
            Hum,
            J,
            // L and TH.
            L,
            // F and V, which hold the lower lip.
            F
        }

        // Frames the mouth takes to reach a sound: the time the sound lasts, between those two.
        private const int ShortestSoundBlend = 5;
        private const int LongestSoundBlend = 10;
        // One blink comes in each of these stretches of time, at a moment of its own.
        private const int BlinkPeriod = 210;
        private const int EarliestBlink = 30;
        private const int LatestBlink = 180;
        // Frames the lids take to close, then to open again; they stay closed in between.
        private const int LidFrames = 5;
        private const int ClosedLidFrames = 3;

        public readonly List<SceneExpressionPart> ListExpressionPart;
        public readonly List<SceneSoundPart> ListSoundPart;
        // The expressions of the lines said since the last face cue, over the one it gave.
        private readonly List<SceneExpressionPart> ListLinePart;
        // How far each part of the face goes from the open side of its expression, at 0, to its closed side, at 1: the teeth of a laugh show with an open mouth.
        public float ClosedBrowPart { get; private set; }
        public float ClosedEyePart { get; private set; }
        public float ClosedMouthPart { get; private set; }
        // How far a blink closes the lids, whatever the eyes do besides.
        public float BlinkPart { get; private set; }
        // How much of its blinks the face keeps: 1 for all, 0 for someone who stares.
        private float KeptBlinkPart;
        // How far the eyes leave what is in front of the face for the point they look at.
        public float LookPart { get; private set; }
        // That point, in the scene.
        public Vector3 LookPoint { get; private set; }
        // How far the head turns toward that point, whatever is left for the eyes.
        public float HeadPart { get; private set; }
        // Where the eyes turn from there, in degrees: to the left of the face and up.
        public float LookYaw { get; private set; }
        public float LookPitch { get; private set; }

        public SceneFacePose()
        {
            ListExpressionPart = new List<SceneExpressionPart>();
            ListSoundPart = new List<SceneSoundPart>();
            ListLinePart = new List<SceneExpressionPart>();
            Rest();
        }

        /// <summary>
        /// The face of someone who feels nothing and says nothing.
        /// </summary>
        public void Rest()
        {
            ListExpressionPart.Clear();
            ListExpressionPart.Add(new SceneExpressionPart(SceneDialoguePage.Expressions.Neutral, 1));
            ListSoundPart.Clear();
            ListSoundPart.Add(new SceneSoundPart(MouthSounds.Silence, 1));
            ListLinePart.Clear();
            ClosedBrowPart = 0;
            ClosedEyePart = 0;
            ClosedMouthPart = 1;
            BlinkPart = 0;
            KeptBlinkPart = 1;
            LookPart = 0;
            HeadPart = 0;
            LookPoint = Vector3.Zero;
            LookYaw = 0;
            LookPitch = 0;
        }

        /// <summary>
        /// Moves the face toward what a cue asks for: 0 leaves it as it is, 1 takes it all the way.
        /// </summary>
        public void MoveToCue(SceneFace FaceCue, float Part)
        {
            MoveToExpression(FaceCue.Expression, Part);
            ClosedBrowPart = MathHelper.Lerp(ClosedBrowPart, FaceCue.ClosedBrows / 100, Part);
            ClosedEyePart = MathHelper.Lerp(ClosedEyePart, FaceCue.ClosedEyes / 100, Part);
            ClosedMouthPart = MathHelper.Lerp(ClosedMouthPart, FaceCue.ClosedMouth / 100, Part);
            LookYaw = MathHelper.Lerp(LookYaw, FaceCue.LookYaw, Part);
            LookPitch = MathHelper.Lerp(LookPitch, FaceCue.LookPitch, Part);
            float CueHeadPart = 0;
            if (FaceCue.LooksAtSomething())
            {
                CueHeadPart = FaceCue.HeadTurn / 100;
            }

            HeadPart = MathHelper.Lerp(HeadPart, CueHeadPart, Part);
            float CueBlinkPart = 0;
            if (FaceCue.Blinks)
            {
                CueBlinkPart = 1;
            }

            KeptBlinkPart = MathHelper.Lerp(KeptBlinkPart, CueBlinkPart, Part);
            LeaveLines(Part);
        }

        /// <summary>
        /// Moves the face toward the expression of a line. A line without one gives it back the face its cues say.
        /// </summary>
        public void MoveToLine(SceneDialoguePage.Expressions Expression, float Part)
        {
            LeaveLines(Part);
            if (Expression != SceneDialoguePage.Expressions.Neutral)
            {
                ListLinePart.Add(new SceneExpressionPart(Expression, Part));
            }
        }

        private void LeaveLines(float Part)
        {
            foreach (SceneExpressionPart LinePart in ListLinePart)
            {
                LinePart.Part *= 1 - Part;
            }
        }

        /// <summary>
        /// Puts the expressions of the lines over the one of the cues, once all of them are known.
        /// </summary>
        public void ShowLines()
        {
            float LaterPart = 0;
            foreach (SceneExpressionPart LinePart in ListLinePart)
            {
                LaterPart += LinePart.Part;
            }

            foreach (SceneExpressionPart LinePart in ListLinePart)
            {
                LaterPart -= LinePart.Part;
                if (LinePart.Part > 0)
                {
                    // Those that come after it take their share of what it gets here.
                    MoveToExpression(LinePart.Expression, Math.Min(1, LinePart.Part / (1 - LaterPart)));
                }
            }

            ListLinePart.Clear();
        }

        private void MoveToExpression(SceneDialoguePage.Expressions Expression, float Part)
        {
            SceneExpressionPart ReachedPart = null;
            for (int E = ListExpressionPart.Count - 1; E >= 0; E--)
            {
                SceneExpressionPart ShownPart = ListExpressionPart[E];
                ShownPart.Part *= 1 - Part;
                if (ShownPart.Expression == Expression)
                {
                    ReachedPart = ShownPart;
                }
                else if (ShownPart.Part <= 0)
                {
                    ListExpressionPart.RemoveAt(E);
                }
            }

            if (ReachedPart != null)
            {
                ReachedPart.Part += Part;
            }
            else if (Part > 0)
            {
                ListExpressionPart.Add(new SceneExpressionPart(Expression, Part));
            }
        }

        public void MoveToSound(MouthSounds Sound, float Part)
        {
            SceneSoundPart ReachedPart = null;
            for (int S = ListSoundPart.Count - 1; S >= 0; S--)
            {
                SceneSoundPart ShownPart = ListSoundPart[S];
                ShownPart.Part *= 1 - Part;
                if (ShownPart.Sound == Sound)
                {
                    ReachedPart = ShownPart;
                }
                else if (ShownPart.Part <= 0)
                {
                    ListSoundPart.RemoveAt(S);
                }
            }

            if (ReachedPart != null)
            {
                ReachedPart.Part += Part;
            }
            else if (Part > 0)
            {
                ListSoundPart.Add(new SceneSoundPart(Sound, Part));
            }
        }

        /// <summary>
        /// Moves the eyes toward a point of the scene.
        /// </summary>
        public void LookAt(Vector3 Point, float Part)
        {
            // Eyes that looked at nothing go straight to the point; the others leave the one they had.
            if (LookPart > 0)
            {
                LookPoint = Vector3.Lerp(LookPoint, Point, Part);
            }
            else
            {
                LookPoint = Point;
            }

            LookPart = MathHelper.Lerp(LookPart, 1, Part);
        }

        /// <summary>
        /// Moves the eyes back toward what is in front of the face.
        /// </summary>
        public void LookAhead(float Part)
        {
            LookPart = MathHelper.Lerp(LookPart, 0, Part);
        }

        /// <summary>
        /// Moves the mouth as it is that many frames after the first of these sounds. Each sound comes over what is left of those before it.
        /// </summary>
        public void Say(List<SceneSpokenSound> ListSound, float ElapsedFrames)
        {
            int SoundStart = 0;
            int LastSoundIndex = 0;
            while (LastSoundIndex < ListSound.Count && SoundStart + ListSound[LastSoundIndex].FrameCount <= ElapsedFrames)
            {
                SoundStart += ListSound[LastSoundIndex].FrameCount;
                LastSoundIndex++;
            }

            // The mouth only keeps something of the sounds that come after the last one it had the time to reach.
            int FirstSoundIndex = LastSoundIndex;
            while (FirstSoundIndex > 0 && (FirstSoundIndex == LastSoundIndex || ListSound[FirstSoundIndex].FrameCount < ShortestSoundBlend))
            {
                FirstSoundIndex--;
                SoundStart -= ListSound[FirstSoundIndex].FrameCount;
            }

            for (int S = FirstSoundIndex; S <= LastSoundIndex; S++)
            {
                // The sound that comes next stops this one on its way.
                float SoundFrames = ElapsedFrames - SoundStart;
                if (S == ListSound.Count)
                {
                    MoveToSound(MouthSounds.Silence, GetSoundPart(SoundFrames, ShortestSoundBlend));
                    return;
                }

                SceneSpokenSound SpokenSound = ListSound[S];
                MoveToSound(SpokenSound.Sound, GetSoundPart(Math.Min(SoundFrames, SpokenSound.FrameCount), GetSoundBlend(SpokenSound)));
                SoundStart += SpokenSound.FrameCount;
            }
        }

        private static int GetSoundBlend(SceneSpokenSound SpokenSound)
        {
            if (SpokenSound.Sound == MouthSounds.M || SpokenSound.Sound == MouthSounds.F)
            {
                return ShortestSoundBlend;
            }

            return Math.Clamp(SpokenSound.FrameCount, ShortestSoundBlend, LongestSoundBlend);
        }

        /// <summary>
        /// How far the mouth is on its way to a sound, that many frames after it left.
        /// </summary>
        public static float GetSoundPart(float SoundFrames, int BlendFrames)
        {
            return Math.Clamp(SoundFrames / BlendFrames, 0, 1);
        }

        /// <summary>
        /// Closes the lids when it is time to: the same frame of a scene always finds a character with the same eyes, and two characters don't blink together.
        /// </summary>
        public void Blink(string CharacterName, float MotionFrame)
        {
            int PeriodIndex = Convert.ToInt32(Math.Floor(MotionFrame / BlinkPeriod));
            float BlinkFrames = MotionFrame - PeriodIndex * BlinkPeriod - GetBlinkFrame(CharacterName, PeriodIndex);
            float OpeningFrames = BlinkFrames - LidFrames - ClosedLidFrames;
            BlinkPart = Math.Clamp(Math.Min(BlinkFrames / LidFrames, 1 - OpeningFrames / LidFrames), 0, 1) * KeptBlinkPart;
        }

        private static int GetBlinkFrame(string CharacterName, int PeriodIndex)
        {
            uint Mix = 2166136261;
            foreach (char Letter in CharacterName + PeriodIndex)
            {
                unchecked
                {
                    Mix = (Mix ^ Letter) * 16777619;
                }
            }

            Mix ^= Mix >> 15;
            return EarliestBlink + Convert.ToInt32(Mix % (LatestBlink - EarliestBlink));
        }

        /// <summary>
        /// The expression the face has the most of, for a face that shows one at a time.
        /// </summary>
        public SceneDialoguePage.Expressions GetMainExpression()
        {
            SceneExpressionPart MainPart = ListExpressionPart[0];
            foreach (SceneExpressionPart ShownPart in ListExpressionPart)
            {
                if (ShownPart.Part > MainPart.Part)
                {
                    MainPart = ShownPart;
                }
            }

            return MainPart.Expression;
        }
    }
}
