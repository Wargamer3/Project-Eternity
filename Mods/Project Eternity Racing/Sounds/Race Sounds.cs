using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Sounds;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Plays a race's sounds on its own cue device, in simulation units, heard from the camera. A sound a ship plays is heard unplaced by the player
    /// watching that ship, as the original's ClientHearSound does for the view target, and where it was played by the others.
    /// The world's effects and music fade in from the start of the map; once every player has finished, the effects fade out and the music stops.
    /// As the original's level loads its sounds with the map, the race's cues and their waves are loaded while the race loads, so that playing one reads
    /// nothing from the disk: the settings' here, the others by the classes that play them.
    /// </summary>
    public class RaceSounds
    {
        public const string SoundsFolder = "Content/Racing/Sounds/";
        /// <summary>
        /// The cue parameter the original's collision sounds get the impact's intensity in.
        /// </summary>
        private const string ImpactParameter = "InputFloat";

        public readonly SoundCueDevice Device;
        public readonly RaceSoundSettings Settings;
        /// <summary>
        /// The ship the camera follows, whose player hears its sounds unplaced.
        /// </summary>
        public Vehicule WatchedShip;
        /// <summary>
        /// Seconds since the map started, and since every player finished once they have.
        /// </summary>
        private float WorldTime = 0f;
        private float RaceEndWorldTime = 0f;
        private bool IsRaceOverForPlayers = false;
        private bool HasListenerLocation = false;

        public RaceSounds()
        {
            Device = new SoundCueDevice();
            Settings = new RaceSoundSettings();
            Device.WorldEffectsVolume = 0f;
            Device.WorldMusicVolume = 0f;
            LoadSettingsSounds();
        }

        public SoundCue GetCue(string CueName)
        {
            return Device.LoadCue(SoundsFolder + CueName + SoundCue.CueExtension);
        }

        /// <summary>
        /// Reads the cue of a sound the race may play and loads its waves; an empty name loads nothing.
        /// </summary>
        public void LoadSound(string CueName)
        {
            if (CueName.Length > 0)
            {
                GetCue(CueName);
            }
        }

        private void LoadSettingsSounds()
        {
            LoadSound(Settings.CheckpointSound);
            LoadSound(Settings.LapSound);
            LoadSound(Settings.LastLapSound);
            LoadSound(Settings.WeaponGateSound);
            LoadSound(Settings.CountdownTickSound);
            LoadSound(Settings.CountdownStartSound);
            LoadSound(Settings.TrackMineExplosionSound);
            LoadSound(Settings.KnockoutWarningSound);
            LoadSound(Settings.KnockoutEliminatedPlayerSound);
            LoadSound(Settings.KnockoutEliminatedOtherSound);
            LoadSound(Settings.ExplodedSound);
            LoadSound(Settings.FirstPlaceSound);
            LoadSound(Settings.FirstPlaceMusic);
            LoadSound(Settings.SecondPlaceSound);
            LoadSound(Settings.SecondPlaceMusic);
            LoadSound(Settings.ThirdPlaceSound);
            LoadSound(Settings.ThirdPlaceMusic);
            LoadSound(Settings.FinishSound);
            LoadSound(Settings.FinishMusic);
            LoadSound(Settings.EliminatedSound);
            LoadSound(Settings.EliminatedMusic);
            LoadSound(Settings.PauseSound);
            LoadSound(Settings.UnpauseSound);
            LoadSound(Settings.SelectionUpSound);
            LoadSound(Settings.SelectionDownSound);
            LoadSound(Settings.ConfirmSound);
            LoadSound(Settings.ForfeitSound);
        }

        /// <summary>
        /// Plays the cue once at Location, without an owner, giving its InputFloat parameter the impact's intensity as the original's collision sounds do.
        /// </summary>
        public void PlayImpactAt(SoundCue ImpactCue, Vector3 Location, float Intensity)
        {
            SoundCuePlayback NewSound = Device.CreateSound(ImpactCue);
            NewSound.Location = Location;
            NewSound.SetParameter(ImpactParameter, Intensity);
            NewSound.Play();
        }

        /// <summary>
        /// A sound to start and stop again; without a cue name, one that plays nothing.
        /// </summary>
        public RaceSound CreateSound(string CueName)
        {
            if (CueName.Length == 0)
            {
                return new RaceSound();
            }

            return new RaceSound(Device.CreateSound(GetCue(CueName)));
        }

        /// <summary>
        /// The original's PlaySound of an actor: the player watching the ship hears it unplaced, the others at Location, moving with the ship.
        /// </summary>
        public void PlayFromShip(string CueName, Vehicule SourceShip, Vector3 Location)
        {
            if (CueName.Length == 0)
            {
                return;
            }

            if (SourceShip == WatchedShip)
            {
                Device.PlayUnspatialized(GetCue(CueName));
                return;
            }

            SoundCuePlayback NewSound = Device.CreateSound(GetCue(CueName));
            NewSound.Location = Location;
            NewSound.Velocity = ToXna(SourceShip.Simulation.PhysicsState.LinearVelocity);
            NewSound.HasOwner = true;
            NewSound.Play();
        }

        /// <summary>
        /// Plays the sound once at Location, without an owner.
        /// </summary>
        public void PlayAt(string CueName, Vector3 Location)
        {
            if (CueName.Length > 0)
            {
                Device.PlayAt(GetCue(CueName), Location);
            }
        }

        /// <summary>
        /// Plays the sound once to the player, unplaced, as the original's ClientPlaySound.
        /// </summary>
        public void PlayToPlayer(string CueName)
        {
            if (CueName.Length > 0)
            {
                Device.PlayUnspatialized(GetCue(CueName));
            }
        }

        /// <summary>
        /// Puts the listener at the camera, in simulation units, with the camera's right side; its velocity comes from its move since the last frame.
        /// </summary>
        public void UpdateListener(Vector3 CameraLocation, Vector3 CameraRight, float DeltaTime)
        {
            SoundCueListener Listener = Device.Listener;
            if (HasListenerLocation && DeltaTime > 0f)
            {
                Listener.Velocity = (CameraLocation - Listener.Position) / DeltaTime;
            }

            Listener.Position = CameraLocation;
            Listener.Right = CameraRight;
            HasListenerLocation = true;
        }

        /// <summary>
        /// Once every player has finished, the scenery's music fades out over MusicFadeOutTime and the effects over EffectsFadeOutTime.
        /// </summary>
        /// <summary>
        /// The player's options give the effects and the music their volumes, as the original's audio device takes them.
        /// </summary>
        public void ApplyVolumes(RacingOptions Options)
        {
            Device.EffectsVolume = Options.GetEffectsVolume();
            Device.MusicVolume = Options.GetMusicVolume();
        }

        public void EndRaceForPlayers(SoundCue MusicCue)
        {
            if (IsRaceOverForPlayers)
            {
                return;
            }

            IsRaceOverForPlayers = true;
            RaceEndWorldTime = WorldTime;
            if (MusicCue != null)
            {
                Device.FadeOutCue(MusicCue, Settings.MusicFadeOutTime);
            }
        }

        public void Update(float DeltaTime)
        {
            WorldTime += DeltaTime;
            if (IsRaceOverForPlayers)
            {
                Device.WorldEffectsVolume = Math.Clamp(1f - (WorldTime - RaceEndWorldTime) / Settings.EffectsFadeOutTime, 0f, 1f);
            }
            else
            {
                Device.WorldEffectsVolume = Math.Min(WorldTime / Settings.EffectsFadeInTime, 1f);
            }

            Device.WorldMusicVolume = Math.Min(WorldTime / Settings.MusicFadeInTime, 1f);
            Device.Update(DeltaTime);
        }

        /// <summary>
        /// Holds every sound but the interface's while the race is paused, as the original's audio device does while the game does not tick.
        /// </summary>
        public void SetPaused(bool IsPaused)
        {
            Device.SetPaused(IsPaused);
        }

        /// <summary>
        /// Updates the sounds while the race is paused: only the interface's play, and the world's fades hold with the race.
        /// </summary>
        public void UpdatePaused(float DeltaTime)
        {
            Device.Update(DeltaTime);
        }

        public void Release()
        {
            Device.Release();
        }

        public static Vector3 ToXna(System.Numerics.Vector3 Value)
        {
            return new Vector3(Value.X, Value.Y, Value.Z);
        }
    }
}
