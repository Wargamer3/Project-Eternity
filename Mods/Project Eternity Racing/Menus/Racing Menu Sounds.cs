using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Sounds;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The menus' sounds, the original skin's cues for the lists and scenes, read from the Menus section of the racing sounds ini:
    /// ListUp and ListDown as a list's current entry moves, SceneOpened as a choice opens the next menu, SceneClosed as one goes back.
    /// The menus of one visit share them, so a sound started by a menu keeps playing in the next. The menus' music is the auto played sounds of
    /// the menus' world, MenuScenery, as the original's Customization level plays MenuMusic from its AmbientSound_0: it plays from the title on,
    /// stops while a race replaces the menus' world and plays again when the menus come back, or when the credits end (PlayMenuBGM).
    /// </summary>
    public class RacingMenuSounds
    {
        private const string SoundsIniPath = "Content/Racing/Racing Sounds.ini";
        private const string SceneryFolder = "Content/Racing/Scenery/";
        private const string SceneryExtension = ".glb";

        private readonly SoundCueDevice Device;
        private readonly string ListUpSound;
        private readonly string ListDownSound;
        private readonly string SceneOpenedSound;
        private readonly string SceneClosedSound;
        private readonly string MenuSceneryFilePath;
        private readonly List<SoundCuePlayback> ListMenuMusic;

        public RacingMenuSounds()
        {
            Device = new SoundCueDevice();
            IniFile SoundsIni = IniFile.ReadFromFile(SoundsIniPath);
            Dictionary<string, string> DicMenuValueByField = SoundsIni.ReadHeader("Menus");
            ListUpSound = DicMenuValueByField["ListUpSound"];
            ListDownSound = DicMenuValueByField["ListDownSound"];
            SceneOpenedSound = DicMenuValueByField["SceneOpenedSound"];
            SceneClosedSound = DicMenuValueByField["SceneClosedSound"];
            MenuSceneryFilePath = SceneryFolder + DicMenuValueByField["MenuScenery"] + SceneryExtension;
            ListMenuMusic = new List<SoundCuePlayback>();
        }

        /// <summary>
        /// Plays the list's sound for a move up, -1, or down, 1.
        /// </summary>
        public void PlayListMove(int Direction)
        {
            if (Direction < 0)
            {
                Play(ListUpSound);
            }
            else if (Direction > 0)
            {
                Play(ListDownSound);
            }
        }

        /// <summary>
        /// The player's options give the sounds their volumes.
        /// </summary>
        public void ApplyVolumes(RacingOptions Options)
        {
            Device.EffectsVolume = Options.GetEffectsVolume();
            Device.MusicVolume = Options.GetMusicVolume();
        }

        public void PlaySceneOpened()
        {
            Play(SceneOpenedSound);
        }

        public void PlaySceneClosed()
        {
            Play(SceneClosedSound);
        }

        /// <summary>
        /// Starts the auto played sources of the scenery's emitters, unplaced, at their gain and pitch, such as the podium's music. They play until stopped.
        /// </summary>
        public List<SoundCuePlayback> PlaySceneryAutoPlayedSounds(string SceneryFilePath)
        {
            List<SoundCuePlayback> ListSceneryPlayback = new List<SoundCuePlayback>();
            foreach (SceneryAudioEmitter SceneryEmitter in new SceneryAudioReader(new SceneryGlbDocument(SceneryFilePath)).GetListEmitter())
            {
                foreach (SceneryAudioSource AutoPlayedSource in SceneryEmitter.ListSource)
                {
                    if (AutoPlayedSource.IsAutoPlayed)
                    {
                        SoundCuePlayback NewSound = Device.CreateSound(Device.GetCue(AutoPlayedSource.AudioFilePath));
                        NewSound.VolumeMultiplier = AutoPlayedSource.Gain;
                        NewSound.PitchMultiplier = AutoPlayedSource.PitchMultiplier;
                        NewSound.IsSpatialized = false;
                        NewSound.Location = Device.Listener.Position;
                        NewSound.Play();
                        ListSceneryPlayback.Add(NewSound);
                    }
                }
            }

            return ListSceneryPlayback;
        }

        /// <summary>
        /// Starts the menus' music, unless it is playing.
        /// </summary>
        public void StartMenuMusic()
        {
            if (ListMenuMusic.Count == 0)
            {
                ListMenuMusic.AddRange(PlaySceneryAutoPlayedSounds(MenuSceneryFilePath));
            }
        }

        /// <summary>
        /// Cuts the menus' music, as a race's level replaces the menus' world.
        /// </summary>
        public void StopMenuMusic()
        {
            foreach (SoundCuePlayback MenuMusic in ListMenuMusic)
            {
                MenuMusic.Stop();
            }

            ListMenuMusic.Clear();
        }

        /// <summary>
        /// Fades the menus' music out, as FadeOutAllSounds does when the credits open.
        /// </summary>
        public void FadeOutMenuMusic(float Duration)
        {
            foreach (SoundCuePlayback MenuMusic in ListMenuMusic)
            {
                MenuMusic.FadeOut(Duration, 0f);
            }

            ListMenuMusic.Clear();
        }

        /// <summary>
        /// Starts a cue of the sounds folder, unplaced, such as the credits' music, and gives its playback so it can be faded out.
        /// </summary>
        public SoundCuePlayback PlayMusic(string CueName)
        {
            return Device.PlayUnspatialized(Device.GetCue(RaceSounds.SoundsFolder + CueName + SoundCue.CueExtension));
        }

        public void Update(float DeltaTime)
        {
            Device.Update(DeltaTime);
        }

        public void Release()
        {
            Device.Release();
        }

        private void Play(string CueName)
        {
            if (CueName.Length > 0)
            {
                Device.PlayUnspatialized(Device.GetCue(RaceSounds.SoundsFolder + CueName + SoundCue.CueExtension));
            }
        }
    }
}
