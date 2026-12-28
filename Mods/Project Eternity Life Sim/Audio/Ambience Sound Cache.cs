using System;
using System.Collections.Generic;
using System.IO;
using FMOD;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Keeps the loaded ambience sounds by file, so a loop that stops lends its sound to the next loop of the same file instead of
    // loading the file again. The FMOD wrapper drives one channel per sound, so each loop playing at once holds its own sound.
    public class AmbienceSoundCache
    {
        readonly Dictionary<string, List<FMODSound>> DicIdleSoundsByPath;
        readonly Dictionary<string, bool> DicPresenceByPath;
        readonly List<FMODSound> ListLoadedSound;

        public AmbienceSoundCache()
        {
            DicIdleSoundsByPath = new Dictionary<string, List<FMODSound>>(StringComparer.OrdinalIgnoreCase);
            DicPresenceByPath = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            ListLoadedSound = new List<FMODSound>();
        }

        // Pieces name their sound file in the editor, so a file that is not there is skipped instead of loaded.
        public bool HasFile(string SoundPath)
        {
            bool IsPresent;
            if (!DicPresenceByPath.TryGetValue(SoundPath, out IsPresent))
            {
                IsPresent = File.Exists(SoundPath);
                DicPresenceByPath.Add(SoundPath, IsPresent);
            }

            return IsPresent;
        }

        // An idle sound of the file. Another copy is loaded in the background when every loaded sound of the file is playing.
        public FMODSound TakeSound(string SoundPath)
        {
            List<FMODSound> ListIdleSound;
            if (DicIdleSoundsByPath.TryGetValue(SoundPath, out ListIdleSound) && ListIdleSound.Count > 0)
            {
                FMODSound IdleSound = ListIdleSound[ListIdleSound.Count - 1];
                ListIdleSound.RemoveAt(ListIdleSound.Count - 1);
                return IdleSound;
            }

            FMODSound LoadedSound = new FMODSound(GameScreen.FMODSystem, SoundPath, FMODSound.LoadingModes.Background);
            ListLoadedSound.Add(LoadedSound);
            return LoadedSound;
        }

        public void GiveBack(string SoundPath, FMODSound IdleSound)
        {
            List<FMODSound> ListIdleSound;
            if (!DicIdleSoundsByPath.TryGetValue(SoundPath, out ListIdleSound))
            {
                ListIdleSound = new List<FMODSound>();
                DicIdleSoundsByPath.Add(SoundPath, ListIdleSound);
            }

            ListIdleSound.Add(IdleSound);
        }

        public void Release()
        {
            foreach (FMODSound LoadedSound in ListLoadedSound)
            {
                LoadedSound.Stop();
                SoundSystem.ReleaseSound(LoadedSound);
            }

            ListLoadedSound.Clear();
            DicIdleSoundsByPath.Clear();
            DicPresenceByPath.Clear();
        }
    }
}
