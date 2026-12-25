using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The music and the ambience of a scene of the scene editor played by Dark Cloud 2, which go on after the scene: the cues whose sound file is one of the game's
    /// music banks ("Bright Sky 2/Sounds/BG_108/se0.wav") leave the scene for the game's own player, and so do those of the sound named "Ambience".
    /// </summary>
    public class StorySceneMusic
    {
        private const string MusicBankStart = "BG_";
        private const string SoundStart = "se";
        private const string AmbienceName = "Ambience";
        private const int FramesPerTick = 2;
        private const int NoFrame = -1;

        private readonly ActionMusic Music;
        private readonly List<SceneAudio> ListCue;

        /// <summary>
        /// The frame the cues were played up to.
        /// </summary>
        private int PlayedFrame;

        public StorySceneMusic(ActionMusic Music)
        {
            this.Music = Music;
            ListCue = new List<SceneAudio>();
            PlayedFrame = NoFrame;
        }

        /// <summary>
        /// Takes the cues out of a scene and its boxes, by the frames of the whole scene.
        /// </summary>
        public void TakeCues(CinematicScene Scene)
        {
            ListCue.Clear();
            PlayedFrame = NoFrame;
            foreach (SceneAudio ActiveCue in SceneRoute.CreateJoinedScene(Scene).ListAudio)
            {
                if (IsGameCue(ActiveCue))
                {
                    ListCue.Add(ActiveCue);
                }
            }

            foreach (CinematicScene Timeline in Scene.GetAllTimelines())
            {
                for (int A = Timeline.ListAudio.Count - 1; A >= 0; --A)
                {
                    if (IsGameCue(Timeline.ListAudio[A]))
                    {
                        Timeline.ListAudio.RemoveAt(A);
                    }
                }
            }
        }

        private static bool IsGameCue(SceneAudio AudioCue)
        {
            if (AudioCue.InstanceName == AmbienceName)
            {
                return true;
            }

            bool IsMusicChange = AudioCue.Operation == SceneAudio.Operations.FadeMusic || AudioCue.Operation == SceneAudio.Operations.StopMusic;
            return IsMusicChange || (AudioCue.Operation == SceneAudio.Operations.StartMusic && GetBank(AudioCue.SoundPath).StartsWith(MusicBankStart, StringComparison.Ordinal));
        }

        private static string GetBank(string SoundPath)
        {
            return Path.GetFileName(Path.GetDirectoryName(SoundPath));
        }

        private static int GetEntry(string SoundPath)
        {
            int Entry;
            string FileName = Path.GetFileNameWithoutExtension(SoundPath);
            if (FileName.StartsWith(SoundStart, StringComparison.Ordinal) && int.TryParse(FileName.Substring(SoundStart.Length), out Entry))
            {
                return Entry;
            }

            return 0;
        }

        /// <summary>
        /// Plays the cues up to a frame.
        /// </summary>
        public void PlayTo(int Frame)
        {
            foreach (SceneAudio ActiveCue in ListCue)
            {
                if (ActiveCue.Frame <= PlayedFrame || ActiveCue.Frame > Frame)
                {
                    continue;
                }

                if (ActiveCue.InstanceName == AmbienceName)
                {
                    PlayAmbience(ActiveCue);
                }
                else
                {
                    PlayMusic(ActiveCue);
                }
            }

            PlayedFrame = Math.Max(PlayedFrame, Frame);
        }

        private void PlayAmbience(SceneAudio AmbienceCue)
        {
            if (AmbienceCue.Operation != SceneAudio.Operations.Sound)
            {
                Music.StopAmbience();
                return;
            }

            Music.AmbienceBank = GetBank(AmbienceCue.SoundPath);
            Music.PlayAmbience(GetEntry(AmbienceCue.SoundPath));
            Music.SetAmbienceVolume(AmbienceCue.Volume);
        }

        private void PlayMusic(SceneAudio MusicCue)
        {
            int MusicNumber;
            if (MusicCue.Operation == SceneAudio.Operations.StartMusic && int.TryParse(GetBank(MusicCue.SoundPath).Substring(MusicBankStart.Length), out MusicNumber))
            {
                Music.PlayMusic(MusicNumber, GetEntry(MusicCue.SoundPath));
                Music.ScaleMusicVolume(MusicCue.Volume);
            }
            else if (MusicCue.Operation == SceneAudio.Operations.FadeMusic && MusicCue.Duration >= FramesPerTick)
            {
                Music.FadeOutMusic(MusicCue.Duration / FramesPerTick);
            }
            else
            {
                Music.StopMusic();
            }
        }
    }
}
