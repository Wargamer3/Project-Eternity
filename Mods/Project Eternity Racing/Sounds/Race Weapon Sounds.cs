using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The sounds of the weapons in play, found as RaceWeaponEffects finds their effects: each shot plays its weapon's fire sound from the shooter's ship,
    /// each projectile gets its sounds when it appears, which follow it and stop when the race drops it. A cannon ball plays its blast where it blasts,
    /// a smoke bomb its activation where it starts smoking and a track mine its explosion where it explodes.
    /// Every weapon's sounds are loaded with the race; the track mine's explosion is among the race's settings.
    /// </summary>
    public class RaceWeaponSounds
    {
        private readonly RaceWeapons Weapons;
        private readonly RaceTrackMines TrackMines;
        private readonly RaceStandings Standings;
        private readonly Dictionary<RacingWeapon, int> DicShotCountByWeapon;
        private readonly Dictionary<Rocket, RocketSounds> DicSoundsByRocket;
        private readonly Dictionary<BoostRocket, BoostRocketSounds> DicSoundsByBoostRocket;
        private readonly Dictionary<Magnet, MagnetSounds> DicSoundsByMagnet;
        private readonly Dictionary<ClusterBomb, ClusterBombSounds> DicSoundsByClusterBomb;
        private readonly Dictionary<Cable, CableSounds> DicSoundsByCable;
        private readonly Dictionary<CannonBall, CannonBall.CannonBallStates> DicStateByCannonBall;
        private readonly Dictionary<SmokeBomb, SmokeBomb.SmokeBombStates> DicStateBySmokeBomb;
        private readonly Dictionary<RaceTrackMine, RaceTrackMine.MineStates> DicStateByTrackMine;
        /// <summary>
        /// Filled again each frame: the shot counts and states seen this frame, and the weapons the race dropped.
        /// </summary>
        private readonly Dictionary<RacingWeapon, int> DicHeldShotCountByWeapon;
        private readonly Dictionary<CannonBall, CannonBall.CannonBallStates> DicNewStateByCannonBall;
        private readonly Dictionary<SmokeBomb, SmokeBomb.SmokeBombStates> DicNewStateBySmokeBomb;
        private readonly List<Rocket> ListGoneRocket;
        private readonly List<BoostRocket> ListGoneBoostRocket;
        private readonly List<Magnet> ListGoneMagnet;
        private readonly List<ClusterBomb> ListGoneClusterBomb;
        private readonly List<Cable> ListGoneCable;

        public RaceWeaponSounds(RaceWeapons Weapons, RaceTrackMines TrackMines, RaceStandings Standings, RaceSounds Sounds)
        {
            this.Weapons = Weapons;
            this.TrackMines = TrackMines;
            this.Standings = Standings;

            DicShotCountByWeapon = new Dictionary<RacingWeapon, int>();
            DicSoundsByRocket = new Dictionary<Rocket, RocketSounds>();
            DicSoundsByBoostRocket = new Dictionary<BoostRocket, BoostRocketSounds>();
            DicSoundsByMagnet = new Dictionary<Magnet, MagnetSounds>();
            DicSoundsByClusterBomb = new Dictionary<ClusterBomb, ClusterBombSounds>();
            DicSoundsByCable = new Dictionary<Cable, CableSounds>();
            DicStateByCannonBall = new Dictionary<CannonBall, CannonBall.CannonBallStates>();
            DicStateBySmokeBomb = new Dictionary<SmokeBomb, SmokeBomb.SmokeBombStates>();
            DicStateByTrackMine = new Dictionary<RaceTrackMine, RaceTrackMine.MineStates>();
            DicHeldShotCountByWeapon = new Dictionary<RacingWeapon, int>();
            DicNewStateByCannonBall = new Dictionary<CannonBall, CannonBall.CannonBallStates>();
            DicNewStateBySmokeBomb = new Dictionary<SmokeBomb, SmokeBomb.SmokeBombStates>();
            ListGoneRocket = new List<Rocket>();
            ListGoneBoostRocket = new List<BoostRocket>();
            ListGoneMagnet = new List<Magnet>();
            ListGoneClusterBomb = new List<ClusterBomb>();
            ListGoneCable = new List<Cable>();
            foreach (RaceTrackMine ActiveMine in TrackMines.ListMine)
            {
                DicStateByTrackMine.Add(ActiveMine, ActiveMine.State);
            }

            LoadWeaponSounds(Sounds);
        }

        private void LoadWeaponSounds(RaceSounds Sounds)
        {
            foreach (WeaponSettings WeaponTypeSettings in Weapons.WeaponSettings.GetListSettings())
            {
                Sounds.LoadSound(WeaponTypeSettings.FireSound);
                Sounds.LoadSound(WeaponTypeSettings.AltFireSound);
            }

            RacingWeaponSettings Settings = Weapons.WeaponSettings;
            Sounds.LoadSound(Settings.Rocket.FlyingSound);
            Sounds.LoadSound(Settings.Rocket.BoostingSound);
            Sounds.LoadSound(Settings.Rocket.AttachSound);
            Sounds.LoadSound(Settings.Rocket.DetachSound);
            Sounds.LoadSound(Settings.Magnet.FlyingSound);
            Sounds.LoadSound(Settings.Magnet.ArmingSound);
            Sounds.LoadSound(Settings.Magnet.AttachSound);
            Sounds.LoadSound(Settings.Magnet.DetachSound);
            Sounds.LoadSound(Settings.ClusterBomb.ArmedSound);
            Sounds.LoadSound(Settings.ClusterBomb.ExplosionSound);
            Sounds.LoadSound(Settings.Cable.TightenSound);
            Sounds.LoadSound(Settings.Cable.SpearShipAttachSound);
            Sounds.LoadSound(Settings.Cable.SpearGroundAttachSound);
            Sounds.LoadSound(Settings.Cable.SpearDetachSound);
            Sounds.LoadSound(Settings.VampireCable.RetractSound);
            Sounds.LoadSound(Settings.CannonBall.BlastSound);
            Sounds.LoadSound(Settings.SmokeScreen.ActivateSound);
        }

        public void Update(RaceSounds Sounds, float DeltaTime)
        {
            UpdateShots(Sounds);
            UpdateRockets(Sounds, DeltaTime);
            UpdateBoostRockets(Sounds);
            UpdateMagnets(Sounds, DeltaTime);
            UpdateClusterBombs(Sounds);
            UpdateCables(Sounds);
            UpdateCannonBalls(Sounds);
            UpdateSmokeBombs(Sounds);
            UpdateTrackMines(Sounds);
        }

        /// <summary>
        /// The world units of the weapons taken to the simulation units the sounds are placed in.
        /// </summary>
        public static Vector3 ToSimulationUnits(System.Numerics.Vector3 WorldVector)
        {
            return RaceSounds.ToXna(ShipSimulationSpace.ToSimulationUnits(WorldVector));
        }

        /// <summary>
        /// The velocity of a sound's owner from its move over the frame.
        /// </summary>
        public static Vector3 GetVelocity(Vector3 LastLocation, Vector3 Location, float DeltaTime)
        {
            if (DeltaTime <= 0f)
            {
                return Vector3.Zero;
            }

            return (Location - LastLocation) / DeltaTime;
        }

        private void UpdateShots(RaceSounds Sounds)
        {
            DicHeldShotCountByWeapon.Clear();
            foreach (RaceProgress ShooterProgress in Standings.ListRaceProgress)
            {
                RacingWeapon HeldWeapon = ShooterProgress.Ship.Weapon;
                if (HeldWeapon == null)
                {
                    continue;
                }

                int LastShotCount;
                if (!DicShotCountByWeapon.TryGetValue(HeldWeapon, out LastShotCount))
                {
                    LastShotCount = 0;
                }

                if (HeldWeapon.ShotCount != LastShotCount)
                {
                    string FireSound = Weapons.WeaponSettings.GetSettings(HeldWeapon.WeaponType).GetFireSound(HeldWeapon.IsAltFire);
                    Sounds.PlayFromShip(FireSound, ShooterProgress.Ship, RaceSounds.ToXna(ShooterProgress.Ship.Simulation.PhysicsState.Position));
                }

                DicHeldShotCountByWeapon.Add(HeldWeapon, HeldWeapon.ShotCount);
            }

            DicShotCountByWeapon.Clear();
            foreach (KeyValuePair<RacingWeapon, int> HeldShotCount in DicHeldShotCountByWeapon)
            {
                DicShotCountByWeapon.Add(HeldShotCount.Key, HeldShotCount.Value);
            }
        }

        private void UpdateRockets(RaceSounds Sounds, float DeltaTime)
        {
            foreach (Rocket ActiveRocket in Weapons.Rockets.ListRocket)
            {
                RocketSounds ActiveSounds;
                if (!DicSoundsByRocket.TryGetValue(ActiveRocket, out ActiveSounds))
                {
                    ActiveSounds = new RocketSounds(Weapons.WeaponSettings.Rocket, ActiveRocket, Sounds);
                    DicSoundsByRocket.Add(ActiveRocket, ActiveSounds);
                }

                ActiveSounds.Update(ActiveRocket, Sounds, DeltaTime);
            }

            ListGoneRocket.Clear();
            foreach (KeyValuePair<Rocket, RocketSounds> HeardRocket in DicSoundsByRocket)
            {
                if (!Weapons.Rockets.ListRocket.Contains(HeardRocket.Key))
                {
                    HeardRocket.Value.Remove(Sounds);
                    ListGoneRocket.Add(HeardRocket.Key);
                }
            }

            foreach (Rocket GoneRocket in ListGoneRocket)
            {
                DicSoundsByRocket.Remove(GoneRocket);
            }
        }

        private void UpdateBoostRockets(RaceSounds Sounds)
        {
            foreach (BoostRocket ActiveRocket in Weapons.Rockets.ListBoostRocket)
            {
                BoostRocketSounds ActiveSounds;
                if (!DicSoundsByBoostRocket.TryGetValue(ActiveRocket, out ActiveSounds))
                {
                    ActiveSounds = new BoostRocketSounds(Weapons.WeaponSettings.Rocket, ActiveRocket, Sounds);
                    DicSoundsByBoostRocket.Add(ActiveRocket, ActiveSounds);
                }

                ActiveSounds.Update(ActiveRocket);
            }

            ListGoneBoostRocket.Clear();
            foreach (KeyValuePair<BoostRocket, BoostRocketSounds> HeardRocket in DicSoundsByBoostRocket)
            {
                if (!Weapons.Rockets.ListBoostRocket.Contains(HeardRocket.Key))
                {
                    HeardRocket.Value.Remove(Sounds);
                    ListGoneBoostRocket.Add(HeardRocket.Key);
                }
            }

            foreach (BoostRocket GoneRocket in ListGoneBoostRocket)
            {
                DicSoundsByBoostRocket.Remove(GoneRocket);
            }
        }

        private void UpdateMagnets(RaceSounds Sounds, float DeltaTime)
        {
            foreach (Magnet ActiveMagnet in Weapons.Magnets.ListMagnet)
            {
                MagnetSounds ActiveSounds;
                if (!DicSoundsByMagnet.TryGetValue(ActiveMagnet, out ActiveSounds))
                {
                    ActiveSounds = new MagnetSounds(Weapons.WeaponSettings.Magnet, ActiveMagnet, Sounds);
                    DicSoundsByMagnet.Add(ActiveMagnet, ActiveSounds);
                }

                ActiveSounds.Update(ActiveMagnet, Sounds, DeltaTime);
            }

            ListGoneMagnet.Clear();
            foreach (KeyValuePair<Magnet, MagnetSounds> HeardMagnet in DicSoundsByMagnet)
            {
                if (!Weapons.Magnets.ListMagnet.Contains(HeardMagnet.Key))
                {
                    HeardMagnet.Value.Remove(Sounds);
                    ListGoneMagnet.Add(HeardMagnet.Key);
                }
            }

            foreach (Magnet GoneMagnet in ListGoneMagnet)
            {
                DicSoundsByMagnet.Remove(GoneMagnet);
            }
        }

        private void UpdateClusterBombs(RaceSounds Sounds)
        {
            foreach (ClusterBomb ActiveBomb in Weapons.ClusterBombs.ListClusterBomb)
            {
                ClusterBombSounds ActiveSounds;
                if (!DicSoundsByClusterBomb.TryGetValue(ActiveBomb, out ActiveSounds))
                {
                    ActiveSounds = new ClusterBombSounds(Weapons.WeaponSettings.ClusterBomb, ActiveBomb, Sounds);
                    DicSoundsByClusterBomb.Add(ActiveBomb, ActiveSounds);
                }

                ActiveSounds.Update(ActiveBomb, Sounds);
            }

            ListGoneClusterBomb.Clear();
            foreach (KeyValuePair<ClusterBomb, ClusterBombSounds> HeardBomb in DicSoundsByClusterBomb)
            {
                if (!Weapons.ClusterBombs.ListClusterBomb.Contains(HeardBomb.Key))
                {
                    HeardBomb.Value.Remove();
                    ListGoneClusterBomb.Add(HeardBomb.Key);
                }
            }

            foreach (ClusterBomb GoneBomb in ListGoneClusterBomb)
            {
                DicSoundsByClusterBomb.Remove(GoneBomb);
            }
        }

        private void UpdateCables(RaceSounds Sounds)
        {
            foreach (Cable ActiveCable in Weapons.Cables.ListCable)
            {
                CableSounds ActiveSounds;
                if (!DicSoundsByCable.TryGetValue(ActiveCable, out ActiveSounds))
                {
                    ActiveSounds = new CableSounds(Weapons.WeaponSettings.Cable, Weapons.WeaponSettings.VampireCable, ActiveCable);
                    DicSoundsByCable.Add(ActiveCable, ActiveSounds);
                }

                ActiveSounds.Update(ActiveCable, Sounds);
            }

            ListGoneCable.Clear();
            foreach (Cable HeardCable in DicSoundsByCable.Keys)
            {
                if (!Weapons.Cables.ListCable.Contains(HeardCable))
                {
                    ListGoneCable.Add(HeardCable);
                }
            }

            foreach (Cable GoneCable in ListGoneCable)
            {
                DicSoundsByCable.Remove(GoneCable);
            }
        }

        private void UpdateCannonBalls(RaceSounds Sounds)
        {
            DicNewStateByCannonBall.Clear();
            foreach (CannonBall ActiveCannonBall in Weapons.CannonBalls.ListCannonBall)
            {
                CannonBall.CannonBallStates LastState;
                bool IsKnown = DicStateByCannonBall.TryGetValue(ActiveCannonBall, out LastState);
                if (ActiveCannonBall.State == CannonBall.CannonBallStates.Blasting && (!IsKnown || LastState != CannonBall.CannonBallStates.Blasting))
                {
                    Sounds.PlayAt(Weapons.WeaponSettings.CannonBall.BlastSound, ToSimulationUnits(ActiveCannonBall.Position));
                }

                DicNewStateByCannonBall.Add(ActiveCannonBall, ActiveCannonBall.State);
            }

            DicStateByCannonBall.Clear();
            foreach (KeyValuePair<CannonBall, CannonBall.CannonBallStates> NewState in DicNewStateByCannonBall)
            {
                DicStateByCannonBall.Add(NewState.Key, NewState.Value);
            }
        }

        private void UpdateSmokeBombs(RaceSounds Sounds)
        {
            DicNewStateBySmokeBomb.Clear();
            foreach (SmokeBomb ActiveBomb in Weapons.SmokeScreens.ListSmokeBomb)
            {
                SmokeBomb.SmokeBombStates LastState;
                bool IsKnown = DicStateBySmokeBomb.TryGetValue(ActiveBomb, out LastState);
                if (ActiveBomb.State == SmokeBomb.SmokeBombStates.Smoking && (!IsKnown || LastState != SmokeBomb.SmokeBombStates.Smoking))
                {
                    Sounds.PlayAt(Weapons.WeaponSettings.SmokeScreen.ActivateSound, ToSimulationUnits(ActiveBomb.Position));
                }

                DicNewStateBySmokeBomb.Add(ActiveBomb, ActiveBomb.State);
            }

            DicStateBySmokeBomb.Clear();
            foreach (KeyValuePair<SmokeBomb, SmokeBomb.SmokeBombStates> NewState in DicNewStateBySmokeBomb)
            {
                DicStateBySmokeBomb.Add(NewState.Key, NewState.Value);
            }
        }

        private void UpdateTrackMines(RaceSounds Sounds)
        {
            foreach (RaceTrackMine ActiveMine in TrackMines.ListMine)
            {
                RaceTrackMine.MineStates LastState = DicStateByTrackMine[ActiveMine];
                if (ActiveMine.State == RaceTrackMine.MineStates.Exploding && LastState != RaceTrackMine.MineStates.Exploding)
                {
                    Sounds.PlayAt(Sounds.Settings.TrackMineExplosionSound, RaceSounds.ToXna(ActiveMine.BlastCenter));
                }

                DicStateByTrackMine[ActiveMine] = ActiveMine.State;
            }
        }
    }
}
