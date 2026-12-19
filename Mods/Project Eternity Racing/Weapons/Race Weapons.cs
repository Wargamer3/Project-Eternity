using System;
using System.Collections.Generic;
using XnaVector3 = Microsoft.Xna.Framework.Vector3;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Gives weapons at the depots and runs the ships' weapons during a race.
    /// A ship entering a depot with no ammo left gets a weapon drawn from the rank its gap to the leader puts it in, from the players' distribution
    /// or the bots'.
    /// Once the race has run for the track's weapon distribution time, the intense weapons get their full weights.
    /// A ship held long enough by a vampire spear becomes a vampire. Vampires keep their vampire cable and get nothing from the depots.
    /// A magnet race has no depots: once it starts, every ship without a weapon is given the magnet race's magnet.
    /// </summary>
    public class RaceWeapons
    {
        /// <summary>
        /// Rank drawn from when the gaps cannot place the ship, such as when every ship is at the same distance.
        /// </summary>
        private const int MiddleRankIndex = 8;

        private readonly RaceStandings Standings;
        public readonly List<WeaponDepot> ListWeaponDepot;
        public readonly RacingWeaponSettings WeaponSettings;
        private readonly WeaponDistribution PlayerDistribution;
        private readonly WeaponDistribution BotDistribution;
        private readonly Random WeaponRandom;
        public readonly RaceCables Cables;
        public readonly RaceAirBlasts AirBlasts;
        public readonly RaceCannonBalls CannonBalls;
        public readonly RaceRockets Rockets;
        public readonly RaceMagnets Magnets;
        public readonly RaceClusterBombs ClusterBombs;
        public readonly RaceSmokeScreens SmokeScreens;
        public readonly RaceEMPs EMPs;
        public readonly RaceTimeDilators TimeDilators;
        public readonly RaceForceShields ForceShields;
        public readonly RaceMiniMapBlasts MiniMapBlasts;
        /// <summary>
        /// Ships that became vampires during the last update.
        /// </summary>
        public readonly List<Vehicule> ListConvertedShip;
        private float RaceElapsedTime = 0f;
        private bool HasIncreasedIntenseWeapons = false;

        /// <summary>
        /// The rank headers name the distributions the players and the bots draw from.
        /// </summary>
        public RaceWeapons(RaceStandings Standings, List<WeaponDepot> ListWeaponDepot, ShipWorld World, BotDifficultyConstants.Difficulties Difficulty, string PlayerRankHeader,
            string BotRankHeader)
        {
            this.Standings = Standings;
            this.ListWeaponDepot = ListWeaponDepot;

            WeaponSettings = new RacingWeaponSettings(Standings.RaceMode);
            PlayerDistribution = new WeaponDistribution(WeaponSettings, PlayerRankHeader);
            BotDistribution = new WeaponDistribution(WeaponSettings, BotRankHeader);
            WeaponRandom = new Random();
            MiniMapBlasts = new RaceMiniMapBlasts(WeaponSettings.AirBlast.FinalBlastRadius, WeaponSettings.EMP.FinalBlastRadius);
            Cables = new RaceCables(WeaponSettings.Cable, World, Standings);
            AirBlasts = new RaceAirBlasts(WeaponSettings.AirBlast, World, Standings, MiniMapBlasts);
            SmokeScreens = new RaceSmokeScreens(WeaponSettings.SmokeScreen, World, Standings, MiniMapBlasts);
            CannonBalls = new RaceCannonBalls(WeaponSettings.CannonBall, World, Standings, SmokeScreens, MiniMapBlasts);
            Rockets = new RaceRockets(WeaponSettings.Rocket, World, Standings, Difficulty);
            Magnets = new RaceMagnets(WeaponSettings.Magnet, World, Standings);
            ClusterBombs = new RaceClusterBombs(WeaponSettings.ClusterBomb, World, Standings, Magnets, Rockets);
            EMPs = new RaceEMPs(WeaponSettings.EMP, Standings, Cables, Rockets, Magnets, MiniMapBlasts);
            TimeDilators = new RaceTimeDilators(WeaponSettings.TimeLapse);
            ForceShields = new RaceForceShields(WeaponSettings.Barrier, World, Standings);
            ListConvertedShip = new List<Vehicule>();
        }

        public void Update(float DeltaTime)
        {
            ListConvertedShip.Clear();
            if (Standings.Countdown.IsRacing())
            {
                RaceElapsedTime += DeltaTime;
            }

            if (!HasIncreasedIntenseWeapons && RaceElapsedTime > Standings.TrackInfo.WeaponDistributionTimer)
            {
                PlayerDistribution.IncreaseIntenseWeapons();
                BotDistribution.IncreaseIntenseWeapons();
                HasIncreasedIntenseWeapons = true;
            }

            foreach (WeaponDepot ActiveWeaponDepot in ListWeaponDepot)
            {
                UpdateShipsInDepot(ActiveWeaponDepot);
            }

            if (Standings.RaceMode == RacingMap.RaceModes.Magnet && Standings.Countdown.IsRacing())
            {
                GiveMagnetMayhemWeapons();
            }

            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                RacingWeapon ShipWeapon = ActiveRaceProgress.Ship.Weapon;
                if (ShipWeapon != null)
                {
                    ShipWeapon.Update(DeltaTime);
                }
            }

            MiniMapBlasts.Update(DeltaTime);
            Cables.Update(DeltaTime);
            AirBlasts.Update(DeltaTime);
            CannonBalls.Update(DeltaTime);
            Rockets.Update(DeltaTime);
            Magnets.Update(DeltaTime);
            ClusterBombs.Update(DeltaTime);
            SmokeScreens.Update(DeltaTime);
            EMPs.Update(DeltaTime);
            TimeDilators.Update(DeltaTime);
            ForceShields.Update(DeltaTime);

            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                UpdateVampireDrain(ActiveRaceProgress.Ship, DeltaTime);
            }
        }

        /// <summary>
        /// A spear left in a ship that has become a vampire falls off.
        /// </summary>
        private void UpdateVampireDrain(Vehicule DrainedShip, float DeltaTime)
        {
            VampireDrain ShipDrain = DrainedShip.Drain;
            if (DrainedShip.IsVampire)
            {
                if (ShipDrain.IsHooked)
                {
                    ShipDrain.HookingSpear.Detach();
                    ShipDrain.Stop();
                }

                return;
            }

            ShipDrain.UpdateDrain(DeltaTime, DrainedShip, WeaponSettings.VampireCable);
            if (ShipDrain.IsConversionComplete(WeaponSettings.VampireCable))
            {
                MakeVampire(DrainedShip);
                ListConvertedShip.Add(DrainedShip);
            }
        }

        /// <summary>
        /// The ship lets go of its own cable and takes a vampire cable. Its paint drops its glow and shows the converted vampire's (0x82C5AC50),
        /// and every ship that is not a vampire shows the prey's (0x82C5A41C).
        /// </summary>
        public void MakeVampire(Vehicule NewVampire)
        {
            bool IsAltFire = false;
            if (NewVampire.Weapon != null)
            {
                IsAltFire = NewVampire.Weapon.IsAltFire;
            }

            NewVampire.IsVampire = true;
            Cables.ReleaseCablesHeldBy(NewVampire, IsAltFire);
            NewVampire.Weapon = CreateWeapon(RacingWeapon.WeaponTypes.CableVampire, NewVampire);
            NewVampire.Simulation.EffectLayer.Clear();
            NewVampire.Simulation.EffectLayer.Show(ShipEffectLayer.Layers.VampireHit, 0f);
            foreach (RaceProgress PreyProgress in Standings.ListRaceProgress)
            {
                if (!PreyProgress.Ship.IsVampire)
                {
                    PreyProgress.Ship.Simulation.EffectLayer.Show(ShipEffectLayer.Layers.VampirePrey, 0f);
                }
            }
        }

        private void GiveMagnetMayhemWeapons()
        {
            foreach (RaceProgress ArmedProgress in Standings.ListRaceProgress)
            {
                if (ArmedProgress.Ship.Weapon == null)
                {
                    ArmedProgress.Ship.Weapon = CreateWeapon(RacingWeapon.WeaponTypes.Magnet, ArmedProgress.Ship);
                }
            }
        }

        private void UpdateShipsInDepot(WeaponDepot ActiveWeaponDepot)
        {
            foreach (RaceProgress ShipProgress in Standings.ListRaceProgress)
            {
                Vehicule Ship = ShipProgress.Ship;
                System.Numerics.Vector3 WorldPosition = ShipSimulationSpace.ToWorldUnits(Ship.Simulation.PhysicsState.Position);
                bool IsInside = ActiveWeaponDepot.Box.IsInside(new XnaVector3(WorldPosition.X, WorldPosition.Y, WorldPosition.Z));
                bool WasInside = ActiveWeaponDepot.ListShipInside.Contains(Ship);

                if (IsInside && !WasInside)
                {
                    ActiveWeaponDepot.ListShipInside.Add(Ship);
                    if (!Ship.IsVampire && (Ship.Weapon == null || Ship.Weapon.Ammo <= 0))
                    {
                        GiveNewWeapon(ActiveWeaponDepot, ShipProgress);
                        ShowWeaponPickup(Ship);
                        ++ShipProgress.WeaponPickupCount;
                    }
                }
                else if (!IsInside && WasInside)
                {
                    ActiveWeaponDepot.ListShipInside.Remove(Ship);
                }
            }
        }

        /// <summary>
        /// The paint shows the pickup's glow, unless the ship's barrier is up (0x82C32EE8).
        /// </summary>
        private static void ShowWeaponPickup(Vehicule ArmedShip)
        {
            if (!ArmedShip.Simulation.HasActiveBarrier)
            {
                ArmedShip.Simulation.EffectLayer.Show(ShipEffectLayer.Layers.WeaponPickup, 0f);
            }
        }

        /// <summary>
        /// A fixed depot gives its own weapon. The others draw it from the distribution of the ship's rank.
        /// </summary>
        private void GiveNewWeapon(WeaponDepot ActiveWeaponDepot, RaceProgress ShipProgress)
        {
            if (ActiveWeaponDepot.DepotType == WeaponDepot.DepotTypes.Fixed)
            {
                ShipProgress.Ship.Weapon = CreateWeapon(ActiveWeaponDepot.FixedWeaponType, ShipProgress.Ship);
                return;
            }

            int RankIndex = GetRankIndex(ActiveWeaponDepot, ShipProgress);
            WeaponDistribution ShipDistribution = PlayerDistribution;
            if (ShipProgress.IsBot)
            {
                ShipDistribution = BotDistribution;
            }

            RacingWeapon.WeaponTypes DrawnWeaponType = ShipDistribution.PickWeapon(RankIndex, WeaponRandom);
            RacingWeapon.WeaponTypes GivenWeaponType = GetWeaponTypeForPlace(DrawnWeaponType, ShipProgress);

            ShipProgress.Ship.Weapon = CreateWeapon(GivenWeaponType, ShipProgress.Ship);
        }

        private RacingWeapon CreateWeapon(RacingWeapon.WeaponTypes WeaponType, Vehicule WeaponOwner)
        {
            switch (WeaponType)
            {
                case RacingWeapon.WeaponTypes.Cable:
                    return new CableWeapon(WeaponSettings.GetSettings(WeaponType), Cables, WeaponOwner);

                case RacingWeapon.WeaponTypes.AirBlast:
                case RacingWeapon.WeaponTypes.BigBlast:
                    return new AirBlastWeapon(WeaponType, WeaponSettings.GetSettings(WeaponType), AirBlasts, CannonBalls, WeaponOwner);

                case RacingWeapon.WeaponTypes.CannonBall:
                    return new CannonBallWeapon(WeaponSettings.GetSettings(WeaponType), CannonBalls, WeaponOwner);

                case RacingWeapon.WeaponTypes.Rockets:
                case RacingWeapon.WeaponTypes.BigRockets:
                    return new RocketWeapon(WeaponType, WeaponSettings.GetSettings(WeaponType), Rockets, WeaponOwner);

                case RacingWeapon.WeaponTypes.Magnet:
                case RacingWeapon.WeaponTypes.BigMagnet:
                    return new MagnetWeapon(WeaponType, WeaponSettings.GetSettings(WeaponType), Magnets, WeaponOwner,
                        Standings.RaceMode == RacingMap.RaceModes.Magnet && WeaponType == RacingWeapon.WeaponTypes.Magnet, Standings.Countdown);

                case RacingWeapon.WeaponTypes.Cluster:
                case RacingWeapon.WeaponTypes.BigCluster:
                    return new ClusterBombWeapon(WeaponType, WeaponSettings.GetSettings(WeaponType), ClusterBombs, WeaponOwner);

                case RacingWeapon.WeaponTypes.SmokeScreen:
                    return new SmokeScreenWeapon(WeaponSettings.GetSettings(WeaponType), SmokeScreens, WeaponOwner);

                case RacingWeapon.WeaponTypes.EMP:
                    return new EMPWeapon(WeaponSettings.GetSettings(WeaponType), EMPs, WeaponOwner);

                case RacingWeapon.WeaponTypes.Barrier:
                    return new BarrierWeapon(WeaponSettings.GetSettings(WeaponType), ForceShields, WeaponOwner);

                case RacingWeapon.WeaponTypes.TimeLapse:
                    return new TimeLapseWeapon(WeaponSettings.GetSettings(WeaponType), TimeDilators, WeaponOwner);

                case RacingWeapon.WeaponTypes.CableVampire:
                    return new VampireCableWeapon(WeaponSettings.GetSettings(WeaponType), Cables, WeaponOwner, WeaponSettings.VampireCable);

                default:
                    return new RacingWeapon(WeaponType, WeaponSettings.GetSettings(WeaponType));
            }
        }

        /// <summary>
        /// The leader draws from rank 0. The gap from the leader to the last ship, over the depot's scale distance, sets how many ranks are used,
        /// and the ship's own gap places it among them. A pack closer than one rank's share of the scale distance puts every ship but the leader
        /// on the middle rank, as in the original game.
        /// </summary>
        private int GetRankIndex(WeaponDepot ActiveWeaponDepot, RaceProgress ShipProgress)
        {
            List<RaceProgress> ListRankedProgress = Standings.ListRankedProgress;
            if (ListRankedProgress.Count < 2)
            {
                return 0;
            }

            float LeaderDistanceLeft = ListRankedProgress[0].RaceDistanceLeft;
            float LastGap = ListRankedProgress[ListRankedProgress.Count - 1].RaceDistanceLeft - LeaderDistanceLeft;
            float UsedRankFraction = MathF.Min(LastGap / ActiveWeaponDepot.ScaleDistance, 1f);
            int UsedRankCount = (int)MathF.Floor(UsedRankFraction * WeaponDistribution.RankCount);

            float GapFraction = MathF.Min((ShipProgress.RaceDistanceLeft - LeaderDistanceLeft) / LastGap, 1f);
            float RankPosition = MathF.Floor(GapFraction * (UsedRankCount - 1));
            if (float.IsNaN(RankPosition) || RankPosition >= WeaponDistribution.RankCount || RankPosition <= -1f)
            {
                return MiddleRankIndex;
            }

            return (int)RankPosition;
        }

        /// <summary>
        /// A smoke screen only hinders the ships behind, so the last ship gets an air blast instead.
        /// </summary>
        private RacingWeapon.WeaponTypes GetWeaponTypeForPlace(RacingWeapon.WeaponTypes DrawnWeaponType, RaceProgress ShipProgress)
        {
            if (DrawnWeaponType == RacingWeapon.WeaponTypes.SmokeScreen && ShipProgress.Rank == Standings.ListRankedProgress.Count)
            {
                return RacingWeapon.WeaponTypes.AirBlast;
            }

            return DrawnWeaponType;
        }
    }
}
