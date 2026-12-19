using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CCharacter2::SePlay for one character: once a tick, before its motion moves, each sound cue of its motion (ActionSoundCue) whose key frame
    /// the motion's frame is within 1.5 steps of plays, then rests 6 ticks (5 more after this one). A positional character (the default) is heard
    /// from its first entry object, the others at full volume in the middle.
    /// A loop cue is asked for every tick the frame is between its two key frames. The feet cues play the ground's step sounds from the
    /// floor's base bank (left or right, two to each kind of ground), and nothing when the character is off the ground; the others play from
    /// the character's bank or its second bank (the battle bank for Max).
    /// A feet cue, and a character cue marked as a step, also mark the tick as a step (sound_info.foot_effect_wait), which the dungeon reads
    /// once the character moved to raise dust or splash water (CheckFootEffect).
    /// </summary>
    public class ActionSoundCues
    {
        private const float PassedSteps = 1.5f;
        private const int CueRest = 6;

        private readonly List<ActionSoundCue> ListCue;
        private readonly int[] ArrayWait;

        /// <summary>
        /// sound_info.foot_effect_wait: 1 on the tick a step was played, 0 from the next one, -1 before any.
        /// </summary>
        public int FootEffectWait;

        public ActionSoundCues(List<ActionSoundCue> ListCue)
        {
            this.ListCue = ListCue;
            ArrayWait = new int[ListCue.Count];
            FootEffectWait = -1;
        }

        /// <summary>
        /// FootSound is the ground's step sounds under the character (sound_info.foot_sound_id), -1 when it is off the ground. Sounds may be
        /// null: the cues still count their rests and the steps.
        /// </summary>
        public void Step(ActionMotion Motion, bool IsPositional, Vector3 Position, ActionSounds Sounds, string Bank, string SecondBank, string FootBank,
            int FootSound)
        {
            if (FootEffectWait > 0)
            {
                --FootEffectWait;
            }

            string MotionName = Motion.NowMotionName;
            float Frame = Motion.Frame;
            float StepRate = Motion.StepRate;

            float Passed = PassedSteps * StepRate;
            float Low = Frame - Passed;
            float High = Frame + Passed;

            for (int C = 0; C < ListCue.Count; ++C)
            {
                ActionSoundCue ActiveCue = ListCue[C];
                if (ActiveCue.MotionName != MotionName)
                {
                    continue;
                }

                if (ActiveCue.LoopTicks > 0)
                {
                    if (!(Frame < ActiveCue.Frame) && Frame <= ActiveCue.EndFrame)
                    {
                        KeepLoop(ActiveCue, Sounds, Bank, SecondBank);
                    }

                    ArrayWait[C] = 0;
                }
                else if (Low < ActiveCue.Frame && !(High <= ActiveCue.Frame) && ArrayWait[C] == 0)
                {
                    PlayCue(C, ActiveCue, IsPositional, Position, Sounds, Bank, SecondBank, FootBank, FootSound);
                }

                if (ArrayWait[C] > 0)
                {
                    --ArrayWait[C];
                }
            }
        }

        /// <summary>
        /// CCharacter2::CheckFootEffect: the ground's step sounds on the tick of a step, else -1.
        /// </summary>
        public int GetFootEffect(int FootSound)
        {
            if (FootEffectWait <= 0)
            {
                return -1;
            }

            return FootSound;
        }

        private static void KeepLoop(ActionSoundCue ActiveCue, ActionSounds Sounds, string Bank, string SecondBank)
        {
            if (Sounds == null)
            {
                return;
            }

            if (ActiveCue.Kind == ActionSoundCue.SoundKinds.Character)
            {
                Sounds.KeepLoop(Bank, ActiveCue.SoundNumber, ActiveCue.LoopTicks, ActionSounds.LoopVoice);
            }
            else if (ActiveCue.Kind == ActionSoundCue.SoundKinds.Battle)
            {
                Sounds.KeepLoop(SecondBank, ActiveCue.SoundNumber, ActiveCue.LoopTicks, ActionSounds.LoopVoice);
            }
        }

        private void PlayCue(int C, ActionSoundCue ActiveCue, bool IsPositional, Vector3 Position, ActionSounds Sounds, string Bank, string SecondBank,
            string FootBank, int FootSound)
        {
            switch (ActiveCue.Kind)
            {
                case ActionSoundCue.SoundKinds.LeftFoot:
                case ActionSoundCue.SoundKinds.RightFoot:
                    if (FootSound >= 0)
                    {
                        PlaySound(Sounds, FootBank, (int)ActiveCue.Kind + FootSound * 2, IsPositional, Position);
                    }

                    FootEffectWait = 1;
                    ArrayWait[C] = CueRest;
                    break;

                case ActionSoundCue.SoundKinds.Character:
                    PlaySound(Sounds, Bank, ActiveCue.SoundNumber, IsPositional, Position);
                    ArrayWait[C] = CueRest;
                    break;

                case ActionSoundCue.SoundKinds.CharacterFoot:
                    PlaySound(Sounds, Bank, ActiveCue.SoundNumber, IsPositional, Position);
                    ArrayWait[C] = CueRest;
                    FootEffectWait = 1;
                    break;

                case ActionSoundCue.SoundKinds.Battle:
                    PlaySound(Sounds, SecondBank, ActiveCue.SoundNumber, IsPositional, Position);
                    ArrayWait[C] = CueRest;
                    break;
            }
        }

        private static void PlaySound(ActionSounds Sounds, string Bank, int SoundNumber, bool IsPositional, Vector3 Position)
        {
            if (Sounds == null)
            {
                return;
            }

            if (IsPositional)
            {
                Sounds.Play(Bank, SoundNumber, Position);
            }
            else
            {
                Sounds.Play(Bank, SoundNumber);
            }
        }
    }
}
