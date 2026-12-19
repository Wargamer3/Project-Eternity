using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class UnarmedStrikePairPlayback
    {
        private readonly PlayerCharacter Attacker;
        private readonly PlayerCharacter FirstTarget;
        private readonly PlayerCharacter SecondTarget;
        private EncounterStrikePair Strikes;
        private readonly AnimationClass TimelineAnimation;
        private readonly Timeline SoundTrack;
        private readonly int FirstContactFrame;
        private readonly int SecondContactFrame;
        private readonly string Clip;
        private readonly double FirstContactSeconds;
        private readonly double SecondContactSeconds;
        private readonly double Duration;
        private readonly float FirstYaw;
        private readonly float SecondYaw;
        private double ElapsedSeconds;
        private int ContactsPlayed;
        private bool ContactStarted;
        private int NextSoundFrame;
        private bool FirstHit;
        private bool SecondHit;

        private UnarmedStrikePairPlayback(PlayerCharacter Attacker, PlayerCharacter FirstTarget, PlayerCharacter SecondTarget,
            AnimationClass TimelineAnimation, Timeline SoundTrack, int FirstContactFrame, int SecondContactFrame, string Clip, double Duration)
        {
            this.Attacker = Attacker;
            this.FirstTarget = FirstTarget;
            this.SecondTarget = SecondTarget;
            this.TimelineAnimation = TimelineAnimation;
            this.SoundTrack = SoundTrack;
            this.FirstContactFrame = FirstContactFrame;
            this.SecondContactFrame = SecondContactFrame;
            this.Clip = Clip;
            FirstContactSeconds = FirstContactFrame / Timeline.FramesPerSeconds;
            SecondContactSeconds = SecondContactFrame / Timeline.FramesPerSeconds;
            this.Duration = Duration;
            FirstYaw = YawToward(Attacker, FirstTarget, ThirdPersonRig.YawOf(Attacker.RotationMatrix));
            SecondYaw = YawToward(Attacker, SecondTarget, FirstYaw);
        }

        public static UnarmedStrikePairPlayback Prepare(PlayerCharacter Attacker, PlayerCharacter FirstTarget, PlayerCharacter SecondTarget, UnarmedStrikePair Pair)
        {
            LifeSimModel Model = Attacker.Animation.BodyModel;
            string Clip = CharacterAnimation.FindClip(Model, Pair.AnimationClip);
            if (Clip == null || string.IsNullOrEmpty(Pair.AnimationTimelinePath))
            {
                return null;
            }

            string TimelinePath = ContentPaths.GetReadPath("Content/Animations/" + Pair.AnimationTimelinePath + ".pea");
            if (!File.Exists(TimelinePath))
            {
                return null;
            }

            double Duration = Model.AnimationDuration(Clip);
            WorldAnimation Animation = new WorldAnimation(TimelinePath, Model.ModelContent);
            List<int> ListContactFrame = new List<int>();
            for (int L = 0; L < Animation.ListAnimationLayer.BasicLayerCount; L++)
            {
                AddContactFrames(Animation.ListAnimationLayer[L], ListContactFrame);
            }

            ListContactFrame.Sort();
            if (ListContactFrame.Count != 2 || ListContactFrame[0] < 0 || ListContactFrame[0] == ListContactFrame[1]
                || !double.IsFinite(Duration) || ListContactFrame[1] / Timeline.FramesPerSeconds >= Duration)
            {
                return null;
            }

            Timeline SoundTrack = GetSoundTrack(Animation.ListAnimationLayer.EngineLayer);
            return new UnarmedStrikePairPlayback(Attacker, FirstTarget, SecondTarget, Animation, SoundTrack, ListContactFrame[0], ListContactFrame[1], Clip, Duration);
        }

        private static void AddContactFrames(AnimationClass.AnimationLayer Layer, List<int> ListContactFrame)
        {
            foreach (List<Timeline> ListTrack in Layer.DicTimelineEvent.Values)
            {
                foreach (Timeline ContactTrack in ListTrack)
                {
                    if (ContactTrack is MarkerTimeline && ContactTrack.Name == "Strike Contact")
                    {
                        ListContactFrame.AddRange(ContactTrack.Keys);
                    }
                }
            }

            foreach (AnimationClass.AnimationLayer Child in Layer.ListChildren)
            {
                AddContactFrames(Child, ListContactFrame);
            }
        }

        private static Timeline GetSoundTrack(AnimationClass.GameEngineLayer EngineLayer)
        {
            foreach (Timeline Track in EngineLayer.DicTimelineEvent[0])
            {
                if (Track is SFXTimeline)
                {
                    return Track;
                }
            }

            return null;
        }

        public void Begin(EncounterStrikePair Strikes)
        {
            this.Strikes = Strikes;
            Attacker.RotationMatrix = Matrix.CreateRotationY(FirstYaw);
            Attacker.Animation.PlayCombatMotion(Clip);
        }

        public bool Update(GameTime Time)
        {
            ElapsedSeconds = Math.Min(Duration, ElapsedSeconds + Time.ElapsedGameTime.TotalSeconds);
            LifeSimModel Model = Attacker.Animation.BodyModel;
            if (Model != null && Model.ActiveAnimationName == Clip)
            {
                if (Model.AnimationSeconds < ElapsedSeconds)
                {
                    Model.SetAnimationSeconds(ElapsedSeconds);
                }
                else
                {
                    ElapsedSeconds = Model.AnimationSeconds;
                }
            }

            if (!PlayContacts(ElapsedSeconds))
            {
                return false;
            }
            AdvanceSoundTrack();
            if (ElapsedSeconds < Duration)
            {
                return false;
            }

            TimelineAnimation.StopUnboundedSoundLoops();
            Attacker.Animation.EndCombatMotion(Clip);
            return true;
        }

        public void Cancel()
        {
            Strikes.EndBeforeSecondContact();
            TimelineAnimation.StopActiveSounds();
            Attacker.Animation.EndCombatMotion(Clip);
        }

        public bool UpdateSoundTail(GameTime Time)
        {
            ElapsedSeconds += Time.ElapsedGameTime.TotalSeconds;
            TimelineAnimation.UpdateSoundKeyFrame(GetSoundFrame());
            return TimelineAnimation.ListActiveSFX.Count > 0;
        }

        public void StopSounds()
        {
            TimelineAnimation.StopActiveSounds();
        }

        private bool PlayContacts(double Seconds)
        {
            if (ContactsPlayed == 0 && Seconds >= FirstContactSeconds)
            {
                if (!ContactStarted)
                {
                    Strikes.StartFirstContact();
                    ContactStarted = true;
                }
                else
                {
                    Strikes.PlayStages();
                }

                // The motion holds on the contact while the target has a question to answer.
                if (!Strikes.FirstContactPlayed)
                {
                    Attacker.Animation.PauseCombatMotion(Clip, FirstContactSeconds);
                    ElapsedSeconds = FirstContactSeconds;
                    return false;
                }

                FirstHit = Strikes.FirstHit;
                ContactStarted = false;
                Attacker.Animation.ResumeCombatMotion(Clip);
                ContactsPlayed++;
                if (FirstHit)
                {
                    FirstTarget.Animation.ReactToCombatHit();
                }
            }

            if (ContactsPlayed == 1 && FirstTarget != SecondTarget)
            {
                float Progress = Convert.ToSingle(Math.Min(1d, (Seconds - FirstContactSeconds) / (SecondContactSeconds - FirstContactSeconds)));
                Attacker.RotationMatrix = Matrix.CreateRotationY(FirstYaw + MathHelper.WrapAngle(SecondYaw - FirstYaw) * Progress);
            }

            if (ContactsPlayed == 1 && Seconds >= SecondContactSeconds)
            {
                if (!ContactStarted)
                {
                    Strikes.StartSecondContact();
                    ContactStarted = true;
                }
                else
                {
                    Strikes.PlayStages();
                }

                if (!Strikes.IsComplete)
                {
                    Attacker.Animation.PauseCombatMotion(Clip, SecondContactSeconds);
                    ElapsedSeconds = SecondContactSeconds;
                    return false;
                }

                SecondHit = Strikes.SecondHit;
                ContactStarted = false;
                Attacker.Animation.ResumeCombatMotion(Clip);
                ContactsPlayed++;
                if (SecondHit)
                {
                    SecondTarget.Animation.ReactToCombatHit();
                }
            }
            return true;
        }

        private void AdvanceSoundTrack()
        {
            if (SoundTrack == null || AnimationClass.FMODSystem == null)
            {
                return;
            }

            int CurrentFrame = GetSoundFrame();
            while (NextSoundFrame <= CurrentFrame)
            {
                int Frame = NextSoundFrame++;
                if (SoundTrack.ContainsKey(Frame) && (Frame != FirstContactFrame || FirstHit) && (Frame != SecondContactFrame || SecondHit))
                {
                    SoundTrack.SpawnItem(TimelineAnimation, TimelineAnimation.ListAnimationLayer.EngineLayer, Frame);
                }
                TimelineAnimation.UpdateSoundKeyFrame(Frame);
            }
        }

        private int GetSoundFrame()
        {
            return Convert.ToInt32(Math.Floor(ElapsedSeconds * Timeline.FramesPerSeconds));
        }

        private static float YawToward(PlayerCharacter Attacker, PlayerCharacter Target, float CurrentYaw)
        {
            Vector3 Direction = CombatFrame.PositionSeenBy(Attacker, Target) - Attacker.Position;
            if (Direction.X * Direction.X + Direction.Y * Direction.Y <= 0.0001f)
            {
                return CurrentYaw;
            }

            return (float)Math.Atan2(Direction.X, Direction.Y);
        }
    }
}
