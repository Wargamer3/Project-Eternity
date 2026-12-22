using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The attract movie's SoundProcess (title/rushmovi.cpp): the sounds of set 309 and Toan's voice at given frames of the cameras, the wings of the
    /// castle's bat and of Dran, the set's ambience up to the title picture, and one music from the second shot on.
    /// </summary>
    public class AttractSounds
    {
        private const int VoiceSet = 0;
        private const float StreamVolume = 128f;
        private const int MusicCamera = 1;

        private const int CueWait = 5;
        private const int LongCueWait = 10;
        private const int FastCueWait = 3;
        private const int BlowCueWait = 4;

        private const int Patter = 54;
        private const float PatterVolume = 0.75f;
        private const float LowPatterVolume = 0.65f;
        private const int LowHum = 300;
        private const int LowSwell = 302;

        private const float FirstWingFrame = 10f;
        private const string BatFrame = "e04a5";
        private const int BatWing = 346;
        private const int BatWingTicks = 33;
        private const float BatNear = 100f;
        private const float BatFar = 1000f;
        private const int DranWing = 374;
        private const float DranNear = 500f;
        private const float DranFar = 3000f;
        private const string CastleDranFrame = "c12a";
        private const int CastleDran = 1;
        private const int CastleWingFrame = 10;
        private const string DranFrame = "chr_a";
        private const int Dran = 0;
        private const int DranWingFrame = 20;

        /// <summary>
        /// The sounds played so far by number, newest at the end, for the tests.
        /// </summary>
        public readonly List<int> ListPlayed;

        private readonly OpeningStage Stage;
        private readonly DungeonSounds Requests;
        private readonly DungeonSoundPlayer Player;
        private readonly List<AttractSoundCue> ListCue;
        private int WaitTicks;
        private int BatTicks;
        private int DranWait;
        private bool IsMusicStarted;
        private bool IsAmbienceStopped;

        public AttractSounds(OpeningStage Stage, FMOD.SoundSystem SoundSystem)
        {
            this.Stage = Stage;
            Requests = new DungeonSounds();
            Player = null;
            if (SoundSystem != null)
            {
                Player = new DungeonSoundPlayer(SoundSystem.System, OpeningContent.AttractSoundSet);
                Player.VoiceSet = VoiceSet;
            }

            ListPlayed = new List<int>();
            ListCue = new List<AttractSoundCue>();
            WaitTicks = 0;
            BatTicks = 0;
            DranWait = 0;
            IsMusicStarted = false;
            IsAmbienceStopped = false;
            AddCaveCues();
            AddFieldCues();
        }

        /// <summary>
        /// SndAmbientPlay(0), as the movie starts.
        /// </summary>
        public void Start()
        {
            Stage.Sounds.PlayAmbienceFile(BrightSkyContent.GetAmbientMusicPath(OpeningContent.AttractSoundSet, 0), StreamVolume);
        }

        /// <summary>
        /// SndBgmFadeOut: the music goes over a number of ticks.
        /// </summary>
        public void FadeMusic(int Ticks)
        {
            Stage.Sounds.FadeMusic(-StreamVolume / Ticks);
        }

        public void Play(int SoundNumber)
        {
            ListPlayed.Add(SoundNumber);
            Requests.Play(SoundNumber);
        }

        /// <summary>
        /// A tick of a scene, or of the title picture without one.
        /// </summary>
        public void Step(AttractScene ActiveScene)
        {
            StepStreams(ActiveScene == null);
            if (ActiveScene != null && ActiveScene.HasCamera)
            {
                StepBat();
                StepDran(ActiveScene);
                StepCues();
            }

            if (Player != null)
            {
                Player.PlayRequests(Requests, Stage.Camera.Eye, Stage.Camera.Right);
            }

            Requests.ClearRequests();
        }

        public void StopAll()
        {
            Stage.Sounds.StopAll();
            if (Player != null)
            {
                Player.StopAll();
            }
        }

        public void Release()
        {
            if (Player != null)
            {
                Player.Release();
            }
        }

        private void StepStreams(bool IsTitle)
        {
            if (IsTitle && !IsAmbienceStopped)
            {
                IsAmbienceStopped = true;
                Stage.Sounds.StopAmbience();
            }

            if (!IsMusicStarted && Stage.Script.SceneNumber == AttractScenery.CastleScene && Stage.Script.CameraNumber == MusicCamera)
            {
                IsMusicStarted = true;
                Stage.Sounds.PlayMusicFile(BrightSkyContent.GetMusicPath(OpeningContent.AttractMusicSet, 0), StreamVolume);
            }
        }

        private void StepBat()
        {
            if (Stage.Script.SceneNumber != AttractScenery.CastleScene || Stage.Camera.Frame <= FirstWingFrame)
            {
                BatTicks = 0;
                return;
            }

            if (BatTicks == 0)
            {
                PlayAt(BatWing, BatFrame, BatNear, BatFar);
            }

            BatTicks = (BatTicks + 1) % BatWingTicks;
        }

        private void StepDran(AttractScene ActiveScene)
        {
            string WingPlace = DranFrame;
            int DranActor = Dran;
            int WingFrame = DranWingFrame;
            if (Stage.Script.SceneNumber == AttractScenery.CastleScene)
            {
                WingPlace = CastleDranFrame;
                DranActor = CastleDran;
                WingFrame = CastleWingFrame;
            }
            else if (Stage.Script.SceneNumber != AttractScenery.DranScene)
            {
                return;
            }

            if (Stage.Camera.Frame <= FirstWingFrame)
            {
                return;
            }

            if (DranWait > 0)
            {
                --DranWait;
            }
            else if (ActiveScene.GetActorFrame(DranActor) == WingFrame)
            {
                PlayAt(DranWing, WingPlace, DranNear, DranFar);
                DranWait = CueWait;
            }
        }

        private void PlayAt(int SoundNumber, string FrameName, float Near, float Far)
        {
            Matrix FrameWorld;
            if (Stage.Camera.GetFrame(FrameName, out FrameWorld))
            {
                ListPlayed.Add(SoundNumber);
                Requests.PlayAt(SoundNumber, FrameWorld.Translation, Near, Far);
            }
        }

        private void StepCues()
        {
            if (WaitTicks > 0)
            {
                --WaitTicks;
                return;
            }

            int CameraFrame = (int)Stage.Camera.Frame;
            foreach (AttractSoundCue ActiveCue in ListCue)
            {
                if (ActiveCue.CameraNumber != Stage.Script.CameraNumber || ActiveCue.Frame != CameraFrame)
                {
                    continue;
                }

                foreach (int StoppedSound in ActiveCue.ArrayStoppedSound)
                {
                    Requests.Stop(StoppedSound, 0);
                }

                foreach (int SoundNumber in ActiveCue.ArraySound)
                {
                    Play(SoundNumber);
                }

                if (ActiveCue.MixedSound != AttractSoundCue.NoSound)
                {
                    Requests.Mix(ActiveCue.MixedSound, 0, ActiveCue.MixedVolume, 0f);
                }

                WaitTicks = ActiveCue.Wait;
            }
        }

        private void AddCaveCues()
        {
            AttractSoundCue Rain = AddCue(4, 30, CueWait, new int[] { Patter });
            Rain.MixedSound = Patter;
            Rain.MixedVolume = PatterVolume;
            AttractSoundCue Fight = AddCue(5, 10, CueWait, new int[] { 616 });
            Fight.MixedSound = Patter;
            Fight.MixedVolume = LowPatterVolume;
            AddCue(5, 17, CueWait, new int[] { 617 });
            AddCue(5, 23, CueWait, new int[] { 606 });
            AddCue(5, 31, CueWait, new int[] { 607 });
            AddCue(5, 46, CueWait, new int[] { 155 });
            AddCue(5, 50, CueWait, new int[] { 422, 403 });
            AddCue(5, 53, CueWait, new int[] { 610 });
            AddCue(5, 62, CueWait, new int[] { 607 });
            AddCue(5, 65, CueWait, new int[] { 153 });
            AddCue(5, 97, CueWait, new int[] { 606 });
            AddCue(5, 113, CueWait, new int[] { 400, 617 });
            AddCue(5, 119, CueWait, new int[] { 401, 420, 160 });
            AddCue(5, 124, CueWait, new int[] { 612 });
            AddCue(5, 130, CueWait, new int[] { 618 });
            AddCue(6, 47, LongCueWait, new int[] { 345 });
            AddCue(6, 124, CueWait, new int[0]).ArrayStoppedSound = new int[] { Patter };
        }

        private void AddFieldCues()
        {
            AddCue(8, 20, CueWait, new int[] { 395 });
            AddCue(8, 37, CueWait, new int[] { 155 });
            AddCue(8, 57, BlowCueWait, new int[] { 400 });
            AddCue(8, 60, CueWait, new int[] { 160 });
            AddCue(8, 71, CueWait, new int[] { 155 });
            AddCue(8, 86, CueWait, new int[] { 396 });
            AddCue(11, 140, LongCueWait, new int[] { 1746 });
            AddCue(11, 145, LongCueWait, new int[] { 1746 });
            AddCue(11, 158, LongCueWait, new int[] { 1755 });
            AddCue(12, 117, LongCueWait, new int[] { 1747 });
            AddCue(12, 160, LongCueWait, new int[] { 1749 });
            AddCue(14, 87, FastCueWait, new int[] { 360 });
            AddCue(15, 10, CueWait, new int[] { 362, 366 });
            AddCue(15, 18, CueWait, new int[] { 364 });
            AddCue(15, 40, CueWait, new int[] { 363 });
            AddCue(15, 52, CueWait, new int[] { 364 });
            AddCue(15, 72, CueWait, new int[] { 369 });
            AddCue(15, 88, CueWait, new int[] { 365, 370 });
            AddCue(15, 94, CueWait, new int[] { 368 });
            AddCue(17, 2, FastCueWait, new int[] { 1737 });
            AddCue(17, 40, FastCueWait, new int[] { 1727 });
            AddCue(17, 70, FastCueWait, new int[] { 1737, 1729 });
            AddCue(18, 2, CueWait, new int[] { LowHum, LowSwell });
            AddCue(19, 26, CueWait, new int[] { 305 });
            AddCue(19, 56, CueWait, new int[] { 305 });
            AddCue(19, 86, CueWait, new int[] { 305 });
            AddCue(19, 120, CueWait, new int[0]).ArrayStoppedSound = new int[] { LowHum, LowSwell };
        }

        private AttractSoundCue AddCue(int CameraNumber, int Frame, int Wait, int[] ArraySound)
        {
            AttractSoundCue NewCue = new AttractSoundCue(CameraNumber, Frame, Wait, ArraySound);
            ListCue.Add(NewCue);
            return NewCue;
        }
    }
}
