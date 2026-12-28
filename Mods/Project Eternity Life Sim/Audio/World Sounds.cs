using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FMOD;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Plays the sounds of the effects of the world (WorldBursts): each at its place, fainter with distance and on its own side. AmbienceAudio advances and releases them.
    public static class WorldSounds
    {
        // Every sound of Life Sim is read in the background before it is needed: a blow can't wait for the disk.
        private const string Folder = "Life Sim";
        private const string SoundRoot = "Content/SFX/";
        // The faintest one leaves when there are more.
        private const int MostSounds = 32;
        // The same sound twice at once, as that of both hands, is heard once.
        private const float RepeatSeconds = .06f;
        private const float RepeatUnits = 6f * PracticeMath.UnitsPerMeter;
        // How much each one differs from the last one of the same file.
        private const float PitchSpread = .06f;
        private const float FaintestVolume = .004f;

        private static readonly List<WorldSound> ListSound = new List<WorldSound>();
        // The panes of the last picture.
        private static readonly List<SoundEar> ListEar = new List<SoundEar>();
        private static bool IsNewPicture;
        // The walls around the listener.
        private static readonly SoundSurroundings Around = new SoundSurroundings();
        private static readonly Dictionary<string, FMODSound> DicLoadedSoundByPath = new Dictionary<string, FMODSound>(StringComparer.OrdinalIgnoreCase);
        // Not the dice of the rules.
        private static readonly Random PitchDice = new Random();
        private static bool IsPrepared;

        public static int Count { get { return ListSound.Count; } }

        // View: the camera of a pane that draws the world now.
        public static void Hear(Matrix View)
        {
            if (IsNewPicture)
            {
                IsNewPicture = false;
                ListEar.Clear();
            }

            ListEar.Add(new SoundEar(View));
        }

        public static void Start(WorldBurst Source, SoundCue Cue)
        {
            if (GameScreen.FMODSystem == null || !SoundSystem.AudioFound || ListEar.Count == 0)
            {
                return;
            }

            Vector3 Place = Source.GetPlace();
            SoundEar ClosestEar = GetClosestEar(Place);
            float Volume = Cue.Volume * Source.Volume * SoundOptions.GetVolume(Cue.SoundPath);
            if (Volume * WorldSound.GetLoudness(ClosestEar.GetDistance(Place)) < FaintestVolume || IsRepeated(Cue, Place))
            {
                return;
            }

            FMODSound LoadedSound = GetLoadedSound(Cue.SoundPath);
            if (LoadedSound == null || LoadedSound.IsLoading())
            {
                return;
            }

            float Pitch = Source.Pitch * (1f + PitchSpread * (Convert.ToSingle(PitchDice.NextDouble()) * 2f - 1f));
            WorldSound NewSound = new WorldSound(Source, Cue, LoadedSound, Volume, Pitch);
            NewSound.Play(ClosestEar, Around);
            ListSound.Add(NewSound);
            if (ListSound.Count > MostSounds)
            {
                RemoveFaintest();
            }
        }

        // The effect ended before its time: what it still says fades.
        public static void FadeOut(WorldBurst Source)
        {
            foreach (WorldSound ActiveSound in ListSound)
            {
                if (ActiveSound.Source == Source)
                {
                    ActiveSound.FadeOut();
                }
            }
        }

        public static void Advance(float Seconds)
        {
            if (!IsPrepared)
            {
                IsPrepared = true;
                Prepare();
            }

            for (int S = ListSound.Count - 1; S >= 0; S--)
            {
                WorldSound ActiveSound = ListSound[S];
                if (ListEar.Count > 0)
                {
                    ActiveSound.Advance(GetClosestEar(ActiveSound.Source.GetPlace()), Around, Seconds);
                }

                if (ActiveSound.HasEnded())
                {
                    ActiveSound.Stop();
                    ListSound.RemoveAt(S);
                }
            }

            IsNewPicture = true;
        }

        // What stands around the listener. AmbienceAudio looks once per frame.
        public static SoundSurroundings GetSurroundings()
        {
            return Around;
        }

        // On which side of the picture the place is, from -1 to 1.
        public static float GetPan(Vector3 Place)
        {
            if (ListEar.Count == 0)
            {
                return 0f;
            }

            return WorldSound.GetPan(GetClosestEar(Place), Place);
        }

        public static void Stop()
        {
            foreach (WorldSound ActiveSound in ListSound)
            {
                ActiveSound.Stop();
            }

            ListSound.Clear();
            ListEar.Clear();
        }

        public static void Release()
        {
            Stop();
            foreach (FMODSound LoadedSound in DicLoadedSoundByPath.Values)
            {
                if (LoadedSound != null)
                {
                    SoundSystem.ReleaseSound(LoadedSound);
                }
            }

            DicLoadedSoundByPath.Clear();
            IsPrepared = false;
        }

        // The disk already read these files once when a blow or a step needs them.
        private static void ReadEffectsAhead()
        {
            foreach (string EffectFolder in new string[] { BlowEffects.Folder, Footfalls.Folder, DungeonSounds.Folder })
            {
                string FolderPath = Path.GetDirectoryName(TavernEffects.GetAnimationFile(EffectFolder + "Any"));
                if (Directory.Exists(FolderPath))
                {
                    foreach (string FilePath in Directory.GetFiles(FolderPath, "*.pea"))
                    {
                        File.ReadAllBytes(FilePath);
                    }
                }
            }
        }

        private static void Prepare()
        {
            Task.Run(ReadEffectsAhead);
            string FolderPath = ContentPaths.GetReadPath(SoundRoot + Folder);
            if (!Directory.Exists(FolderPath))
            {
                return;
            }

            foreach (string FilePath in Directory.GetFiles(FolderPath, "*.wav", SearchOption.AllDirectories))
            {
                GetLoadedSound(Folder + "/" + Path.GetRelativePath(FolderPath, FilePath).Replace('\\', '/'));
            }
        }

        // Null for a file that isn't there.
        private static FMODSound GetLoadedSound(string SoundPath)
        {
            FMODSound LoadedSound;
            if (DicLoadedSoundByPath.TryGetValue(SoundPath, out LoadedSound))
            {
                return LoadedSound;
            }

            string FilePath = ContentPaths.GetReadPath(SoundRoot + SoundPath);
            if (File.Exists(FilePath))
            {
                LoadedSound = new FMODSound(GameScreen.FMODSystem, FilePath, FMODSound.LoadingModes.Background);
            }

            DicLoadedSoundByPath.Add(SoundPath, LoadedSound);
            return LoadedSound;
        }

        private static bool IsRepeated(SoundCue Cue, Vector3 Place)
        {
            foreach (WorldSound ActiveSound in ListSound)
            {
                if (ActiveSound.SoundPath == Cue.SoundPath && ActiveSound.ElapsedSeconds < RepeatSeconds
                    && Vector3.Distance(ActiveSound.Source.GetPlace(), Place) < RepeatUnits)
                {
                    return true;
                }
            }

            return false;
        }

        private static SoundEar GetClosestEar(Vector3 Place)
        {
            SoundEar ClosestEar = ListEar[0];
            foreach (SoundEar OtherEar in ListEar)
            {
                if (OtherEar.GetDistance(Place) < ClosestEar.GetDistance(Place))
                {
                    ClosestEar = OtherEar;
                }
            }

            return ClosestEar;
        }

        private static void RemoveFaintest()
        {
            int FaintestIndex = 0;
            float LowestVolume = float.MaxValue;
            for (int S = 0; S < ListSound.Count; S++)
            {
                float Volume = ListSound[S].GetVolume(GetClosestEar(ListSound[S].Source.GetPlace()));
                if (Volume < LowestVolume)
                {
                    LowestVolume = Volume;
                    FaintestIndex = S;
                }
            }

            ListSound[FaintestIndex].Stop();
            ListSound.RemoveAt(FaintestIndex);
        }
    }
}
