using System;
using FMOD;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A sound that plays at a place in the world, and follows the effect that makes it.
    public sealed class WorldSound
    {
        // As loud as it gets within this of the ear, then twice as faint each time the distance doubles.
        private const float NearUnits = 5f * PracticeMath.UnitsPerMeter;
        private const float FarthestUnits = 48f * PracticeMath.UnitsPerMeter;
        // What is on one side is still a little in the other ear.
        private const float WidestPan = .75f;
        private const float FadeSeconds = .18f;
        // What a thick wall takes of the volume, and of the high notes.
        private const float WallVolumeShare = .55f;
        private const float WallToneShare = .85f;
        // How long the change takes when one of them passes a corner.
        private const float MufflingSeconds = .2f;

        public readonly WorldBurst Source;
        public readonly string SoundPath;
        private readonly FMODSound Sound;
        private readonly bool IsLooping;
        private readonly float Volume;
        private readonly float Pitch;
        public float ElapsedSeconds;
        // From 1 to 0 once it is told to stop.
        private float FadeShare;
        private bool IsFading;
        // From 0 to 1, how much the walls between take.
        private float Muffling;

        public WorldSound(WorldBurst Source, SoundCue Cue, FMODSound LoadedSound, float Volume, float Pitch)
        {
            this.Source = Source;
            this.Volume = Volume;
            this.Pitch = Pitch;
            SoundPath = Cue.SoundPath;
            IsLooping = Cue.IsLooping;
            Sound = new FMODSound(LoadedSound);
            FadeShare = 1f;
        }

        // Ear: where the closest eye looks from. The walls count from the character that listens instead: the eye goes through them.
        public void Play(SoundEar Ear, SoundSurroundings Around)
        {
            Muffling = Around.GetMuffling(Source.GetPlace());
            Sound.SetLoop(IsLooping);
            Sound.Play(GetVolume(Ear), GetPan(Ear), Pitch);
            Sound.SetMuffling(GetMuffledTone(Muffling));
            Sound.SetEcho(Around.GetEcho());
        }

        public void Advance(SoundEar Ear, SoundSurroundings Around, float Seconds)
        {
            float WantedMuffling = Around.GetMuffling(Source.GetPlace());
            float Step = Seconds / MufflingSeconds;
            Muffling = Math.Clamp(WantedMuffling, Muffling - Step, Muffling + Step);
            Sound.SetMuffling(GetMuffledTone(Muffling));
            ElapsedSeconds += Seconds;
            if (IsFading)
            {
                FadeShare = Math.Max(0f, FadeShare - Seconds / FadeSeconds);
            }

            Sound.SetVolume(GetVolume(Ear));
            Sound.SetPan(GetPan(Ear));
        }

        public void FadeOut()
        {
            IsFading = true;
        }

        public bool HasEnded()
        {
            return FadeShare <= 0f || !Sound.IsPlaying();
        }

        public void Stop()
        {
            Sound.Stop();
        }

        public float GetVolume(SoundEar Ear)
        {
            return Volume * FadeShare * GetLoudness(Ear.GetDistance(Source.GetPlace())) * GetMuffledVolume(Muffling);
        }

        // What is left of the volume behind the walls.
        public static float GetMuffledVolume(float Muffling)
        {
            return 1f - WallVolumeShare * Muffling;
        }

        // How much of the high notes the walls take.
        public static float GetMuffledTone(float Muffling)
        {
            return WallToneShare * Muffling;
        }

        public float GetPan(SoundEar Ear)
        {
            return GetPan(Ear, Source.GetPlace());
        }

        public static float GetPan(SoundEar Ear, Vector3 Place)
        {
            return WidestPan * Ear.GetSide(Place, NearUnits);
        }

        // From 1 beside the ear to 0 at the end of what it hears.
        public static float GetLoudness(float Distance)
        {
            if (Distance >= FarthestUnits)
            {
                return 0f;
            }

            float EndShare = Math.Min(1f, (FarthestUnits - Distance) / (FarthestUnits * .25f));
            return NearUnits / Math.Max(NearUnits, Distance) * EndShare;
        }
    }
}
