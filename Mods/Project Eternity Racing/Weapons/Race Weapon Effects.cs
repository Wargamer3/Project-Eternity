using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The race effects of the weapons in play: each weapon the race holds gets its effect when it appears, which follows it and is taken away
    /// when the race drops it. A magnet's blast outlives the magnet until it is done. An air blast plays its explosion where it starts,
    /// and a smoke cloud plays its smoke where it starts.
    /// </summary>
    public class RaceWeaponEffects
    {
        private readonly RaceWeapons Weapons;
        private readonly Dictionary<Rocket, RocketEffect> DicEffectByRocket;
        private readonly Dictionary<BoostRocket, BoostRocketEffect> DicEffectByBoostRocket;
        private readonly Dictionary<Magnet, MagnetEffect> DicEffectByMagnet;
        private readonly List<MagnetBlastEffect> ListMagnetBlast;
        private readonly Dictionary<ClusterBomb, ClusterBombEffect> DicEffectByClusterBomb;
        private readonly Dictionary<CannonBall, CannonBallEffect> DicEffectByCannonBall;
        private readonly Dictionary<AirBlast, BlastMeshEffect> DicEffectByAirBlast;
        private readonly Dictionary<EMPBlast, BlastMeshEffect> DicEffectByEMPBlast;
        private readonly Dictionary<SmokeBomb, SmokeBombEffect> DicEffectBySmokeBomb;
        private readonly List<SmokeScreen> ListShownSmokeScreen;
        private readonly Dictionary<Cable, CableEffect> DicEffectByCable;
        private readonly Dictionary<ForceShield, ForceShieldEffect> DicEffectByForceShield;
        /// <summary>
        /// The weapons the race dropped this frame, kept to be filled again each frame.
        /// </summary>
        private readonly List<Rocket> ListGoneRocket;
        private readonly List<BoostRocket> ListGoneBoostRocket;
        private readonly List<Magnet> ListGoneMagnet;
        private readonly List<ClusterBomb> ListGoneClusterBomb;
        private readonly List<CannonBall> ListGoneCannonBall;
        private readonly List<AirBlast> ListGoneAirBlast;
        private readonly List<EMPBlast> ListGoneEMPBlast;
        private readonly List<SmokeBomb> ListGoneSmokeBomb;
        private readonly List<Cable> ListGoneCable;
        private readonly List<ForceShield> ListGoneForceShield;

        public RaceWeaponEffects(RaceWeapons Weapons)
        {
            this.Weapons = Weapons;

            DicEffectByRocket = new Dictionary<Rocket, RocketEffect>();
            DicEffectByBoostRocket = new Dictionary<BoostRocket, BoostRocketEffect>();
            DicEffectByMagnet = new Dictionary<Magnet, MagnetEffect>();
            ListMagnetBlast = new List<MagnetBlastEffect>();
            DicEffectByClusterBomb = new Dictionary<ClusterBomb, ClusterBombEffect>();
            DicEffectByCannonBall = new Dictionary<CannonBall, CannonBallEffect>();
            DicEffectByAirBlast = new Dictionary<AirBlast, BlastMeshEffect>();
            DicEffectByEMPBlast = new Dictionary<EMPBlast, BlastMeshEffect>();
            DicEffectBySmokeBomb = new Dictionary<SmokeBomb, SmokeBombEffect>();
            ListShownSmokeScreen = new List<SmokeScreen>();
            DicEffectByCable = new Dictionary<Cable, CableEffect>();
            DicEffectByForceShield = new Dictionary<ForceShield, ForceShieldEffect>();
            ListGoneRocket = new List<Rocket>();
            ListGoneBoostRocket = new List<BoostRocket>();
            ListGoneMagnet = new List<Magnet>();
            ListGoneClusterBomb = new List<ClusterBomb>();
            ListGoneCannonBall = new List<CannonBall>();
            ListGoneAirBlast = new List<AirBlast>();
            ListGoneEMPBlast = new List<EMPBlast>();
            ListGoneSmokeBomb = new List<SmokeBomb>();
            ListGoneCable = new List<Cable>();
            ListGoneForceShield = new List<ForceShield>();
        }

        public void Update(RaceEffects Effects, float DeltaTime)
        {
            UpdateRockets(Effects, DeltaTime);
            UpdateBoostRockets(Effects, DeltaTime);
            UpdateMagnets(Effects, DeltaTime);
            UpdateClusterBombs(Effects);
            UpdateCannonBalls(Effects, DeltaTime);
            UpdateAirBlasts(Effects);
            UpdateEMPBlasts(Effects);
            UpdateSmoke(Effects, DeltaTime);
            UpdateCables(Effects);
            UpdateForceShields(Effects, DeltaTime);
        }

        private void UpdateRockets(RaceEffects Effects, float DeltaTime)
        {
            foreach (Rocket ActiveRocket in Weapons.Rockets.ListRocket)
            {
                RocketEffect ActiveEffect;
                if (!DicEffectByRocket.TryGetValue(ActiveRocket, out ActiveEffect))
                {
                    ActiveEffect = new RocketEffect(Weapons.WeaponSettings.Rocket, ActiveRocket, Effects);
                    DicEffectByRocket.Add(ActiveRocket, ActiveEffect);
                }

                ActiveEffect.Update(ActiveRocket, Effects, DeltaTime);
            }

            ListGoneRocket.Clear();
            foreach (KeyValuePair<Rocket, RocketEffect> ShownRocket in DicEffectByRocket)
            {
                if (!Weapons.Rockets.ListRocket.Contains(ShownRocket.Key))
                {
                    ShownRocket.Value.Remove(Effects);
                    ListGoneRocket.Add(ShownRocket.Key);
                }
            }

            foreach (Rocket GoneRocket in ListGoneRocket)
            {
                DicEffectByRocket.Remove(GoneRocket);
            }
        }

        private void UpdateBoostRockets(RaceEffects Effects, float DeltaTime)
        {
            foreach (BoostRocket ActiveRocket in Weapons.Rockets.ListBoostRocket)
            {
                BoostRocketEffect ActiveEffect;
                if (!DicEffectByBoostRocket.TryGetValue(ActiveRocket, out ActiveEffect))
                {
                    ActiveEffect = new BoostRocketEffect(Weapons.WeaponSettings.Rocket, ActiveRocket, Effects);
                    DicEffectByBoostRocket.Add(ActiveRocket, ActiveEffect);
                }

                ActiveEffect.Update(ActiveRocket, Effects, DeltaTime);
            }

            ListGoneBoostRocket.Clear();
            foreach (KeyValuePair<BoostRocket, BoostRocketEffect> ShownRocket in DicEffectByBoostRocket)
            {
                if (!Weapons.Rockets.ListBoostRocket.Contains(ShownRocket.Key))
                {
                    ShownRocket.Value.Remove(Effects);
                    ListGoneBoostRocket.Add(ShownRocket.Key);
                }
            }

            foreach (BoostRocket GoneRocket in ListGoneBoostRocket)
            {
                DicEffectByBoostRocket.Remove(GoneRocket);
            }
        }

        private void UpdateMagnets(RaceEffects Effects, float DeltaTime)
        {
            foreach (Magnet ActiveMagnet in Weapons.Magnets.ListMagnet)
            {
                MagnetEffect ActiveEffect;
                if (!DicEffectByMagnet.TryGetValue(ActiveMagnet, out ActiveEffect))
                {
                    ActiveEffect = new MagnetEffect(Weapons.WeaponSettings.Magnet, ActiveMagnet, Effects);
                    DicEffectByMagnet.Add(ActiveMagnet, ActiveEffect);
                }

                ActiveEffect.Update(ActiveMagnet, Effects, ListMagnetBlast, DeltaTime);
            }

            ListGoneMagnet.Clear();
            foreach (KeyValuePair<Magnet, MagnetEffect> ShownMagnet in DicEffectByMagnet)
            {
                if (!Weapons.Magnets.ListMagnet.Contains(ShownMagnet.Key))
                {
                    ShownMagnet.Value.Remove(Effects);
                    ListGoneMagnet.Add(ShownMagnet.Key);
                }
            }

            foreach (Magnet GoneMagnet in ListGoneMagnet)
            {
                DicEffectByMagnet.Remove(GoneMagnet);
            }

            for (int B = ListMagnetBlast.Count - 1; B >= 0; --B)
            {
                ListMagnetBlast[B].Update(DeltaTime);
                if (ListMagnetBlast[B].IsFinished)
                {
                    ListMagnetBlast[B].Remove(Effects);
                    ListMagnetBlast.RemoveAt(B);
                }
            }
        }

        private void UpdateClusterBombs(RaceEffects Effects)
        {
            foreach (ClusterBomb ActiveBomb in Weapons.ClusterBombs.ListClusterBomb)
            {
                ClusterBombEffect ActiveEffect;
                if (!DicEffectByClusterBomb.TryGetValue(ActiveBomb, out ActiveEffect))
                {
                    ActiveEffect = new ClusterBombEffect(Weapons.WeaponSettings.ClusterBomb, ActiveBomb, Effects);
                    DicEffectByClusterBomb.Add(ActiveBomb, ActiveEffect);
                }

                ActiveEffect.Update(ActiveBomb);
            }

            ListGoneClusterBomb.Clear();
            foreach (KeyValuePair<ClusterBomb, ClusterBombEffect> ShownBomb in DicEffectByClusterBomb)
            {
                if (!Weapons.ClusterBombs.ListClusterBomb.Contains(ShownBomb.Key))
                {
                    ShownBomb.Value.Remove(ShownBomb.Key, Effects);
                    ListGoneClusterBomb.Add(ShownBomb.Key);
                }
            }

            foreach (ClusterBomb GoneBomb in ListGoneClusterBomb)
            {
                DicEffectByClusterBomb.Remove(GoneBomb);
            }
        }

        private void UpdateCannonBalls(RaceEffects Effects, float DeltaTime)
        {
            foreach (CannonBall ActiveCannonBall in Weapons.CannonBalls.ListCannonBall)
            {
                CannonBallEffect ActiveEffect;
                if (!DicEffectByCannonBall.TryGetValue(ActiveCannonBall, out ActiveEffect))
                {
                    ActiveEffect = new CannonBallEffect(Weapons.WeaponSettings.CannonBall, ActiveCannonBall, Effects);
                    DicEffectByCannonBall.Add(ActiveCannonBall, ActiveEffect);
                }

                ActiveEffect.Update(ActiveCannonBall, Effects, DeltaTime);
            }

            ListGoneCannonBall.Clear();
            foreach (KeyValuePair<CannonBall, CannonBallEffect> ShownCannonBall in DicEffectByCannonBall)
            {
                if (!Weapons.CannonBalls.ListCannonBall.Contains(ShownCannonBall.Key))
                {
                    ShownCannonBall.Value.Remove(Effects);
                    ListGoneCannonBall.Add(ShownCannonBall.Key);
                }
            }

            foreach (CannonBall GoneCannonBall in ListGoneCannonBall)
            {
                DicEffectByCannonBall.Remove(GoneCannonBall);
            }
        }

        private void UpdateAirBlasts(RaceEffects Effects)
        {
            AirBlastSettings Settings = Weapons.WeaponSettings.AirBlast;
            foreach (AirBlast ActiveBlast in Weapons.AirBlasts.ListAirBlast)
            {
                BlastMeshEffect ActiveEffect;
                if (!DicEffectByAirBlast.TryGetValue(ActiveBlast, out ActiveEffect))
                {
                    ActiveEffect = new BlastMeshEffect(Effects, Settings.BlastMesh, Settings.BlastMeshRadius, Settings.OpacityParameter, ActiveBlast.Center, ActiveBlast.Radius);
                    DicEffectByAirBlast.Add(ActiveBlast, ActiveEffect);
                    System.Numerics.Vector3 WorldCenter = ShipSimulationSpace.ToWorldUnits(ActiveBlast.Center);
                    Effects.PlaySystem(Settings.ExplosionEffect, RaceEffects.GetActorToSimulation(WorldCenter, System.Numerics.Vector3.Zero, new Vector3(Settings.ExplosionScale)));
                }

                ActiveEffect.Update(ActiveBlast.Center, ActiveBlast.Radius, ActiveBlast.Opacity);
            }

            ListGoneAirBlast.Clear();
            foreach (KeyValuePair<AirBlast, BlastMeshEffect> ShownBlast in DicEffectByAirBlast)
            {
                if (!Weapons.AirBlasts.ListAirBlast.Contains(ShownBlast.Key))
                {
                    ShownBlast.Value.Remove(Effects);
                    ListGoneAirBlast.Add(ShownBlast.Key);
                }
            }

            foreach (AirBlast GoneBlast in ListGoneAirBlast)
            {
                DicEffectByAirBlast.Remove(GoneBlast);
            }
        }

        private void UpdateEMPBlasts(RaceEffects Effects)
        {
            EMPSettings Settings = Weapons.WeaponSettings.EMP;
            foreach (EMPBlast ActiveBlast in Weapons.EMPs.ListEMPBlast)
            {
                BlastMeshEffect ActiveEffect;
                if (!DicEffectByEMPBlast.TryGetValue(ActiveBlast, out ActiveEffect))
                {
                    ActiveEffect = new BlastMeshEffect(Effects, Settings.BlastMesh, Settings.BlastMeshRadius, Settings.OpacityParameter, ActiveBlast.Location, ActiveBlast.BlastRadius);
                    DicEffectByEMPBlast.Add(ActiveBlast, ActiveEffect);
                }

                ActiveEffect.Update(ActiveBlast.Location, ActiveBlast.BlastRadius, ActiveBlast.Opacity);
            }

            ListGoneEMPBlast.Clear();
            foreach (KeyValuePair<EMPBlast, BlastMeshEffect> ShownBlast in DicEffectByEMPBlast)
            {
                if (!Weapons.EMPs.ListEMPBlast.Contains(ShownBlast.Key))
                {
                    ShownBlast.Value.Remove(Effects);
                    ListGoneEMPBlast.Add(ShownBlast.Key);
                }
            }

            foreach (EMPBlast GoneBlast in ListGoneEMPBlast)
            {
                DicEffectByEMPBlast.Remove(GoneBlast);
            }
        }

        private void UpdateSmoke(RaceEffects Effects, float DeltaTime)
        {
            SmokeScreenSettings Settings = Weapons.WeaponSettings.SmokeScreen;
            foreach (SmokeBomb ActiveBomb in Weapons.SmokeScreens.ListSmokeBomb)
            {
                SmokeBombEffect ActiveEffect;
                if (!DicEffectBySmokeBomb.TryGetValue(ActiveBomb, out ActiveEffect))
                {
                    ActiveEffect = new SmokeBombEffect(Settings, ActiveBomb, Effects);
                    DicEffectBySmokeBomb.Add(ActiveBomb, ActiveEffect);
                }

                ActiveEffect.Update(ActiveBomb, Effects, DeltaTime);
            }

            ListGoneSmokeBomb.Clear();
            foreach (KeyValuePair<SmokeBomb, SmokeBombEffect> ShownBomb in DicEffectBySmokeBomb)
            {
                if (!Weapons.SmokeScreens.ListSmokeBomb.Contains(ShownBomb.Key))
                {
                    ShownBomb.Value.Remove(Effects);
                    ListGoneSmokeBomb.Add(ShownBomb.Key);
                }
            }

            foreach (SmokeBomb GoneBomb in ListGoneSmokeBomb)
            {
                DicEffectBySmokeBomb.Remove(GoneBomb);
            }

            foreach (SmokeScreen ActiveSmokeScreen in Weapons.SmokeScreens.ListSmokeScreen)
            {
                if (!ListShownSmokeScreen.Contains(ActiveSmokeScreen))
                {
                    ListShownSmokeScreen.Add(ActiveSmokeScreen);
                    System.Numerics.Vector3 WorldEmitterLocation = ShipSimulationSpace.ToWorldUnits(ActiveSmokeScreen.EmitterLocation);
                    Effects.PlaySystem(Settings.SmokeEffect, RaceEffects.GetActorToSimulation(WorldEmitterLocation, System.Numerics.Vector3.Zero, Vector3.One));
                }
            }

            for (int S = ListShownSmokeScreen.Count - 1; S >= 0; --S)
            {
                if (!Weapons.SmokeScreens.ListSmokeScreen.Contains(ListShownSmokeScreen[S]))
                {
                    ListShownSmokeScreen.RemoveAt(S);
                }
            }
        }

        private void UpdateCables(RaceEffects Effects)
        {
            foreach (Cable ActiveCable in Weapons.Cables.ListCable)
            {
                CableEffect ActiveEffect;
                if (!DicEffectByCable.TryGetValue(ActiveCable, out ActiveEffect))
                {
                    ActiveEffect = new CableEffect(Weapons.WeaponSettings.Cable, ActiveCable, Effects);
                    DicEffectByCable.Add(ActiveCable, ActiveEffect);
                }

                ActiveEffect.Update(ActiveCable, Effects);
            }

            ListGoneCable.Clear();
            foreach (KeyValuePair<Cable, CableEffect> ShownCable in DicEffectByCable)
            {
                if (!Weapons.Cables.ListCable.Contains(ShownCable.Key))
                {
                    ShownCable.Value.Remove(Effects);
                    ListGoneCable.Add(ShownCable.Key);
                }
            }

            foreach (Cable GoneCable in ListGoneCable)
            {
                DicEffectByCable.Remove(GoneCable);
            }
        }

        private void UpdateForceShields(RaceEffects Effects, float DeltaTime)
        {
            foreach (ForceShield ActiveShield in Weapons.ForceShields.ListForceShield)
            {
                ForceShieldEffect ActiveEffect;
                if (!DicEffectByForceShield.TryGetValue(ActiveShield, out ActiveEffect))
                {
                    ActiveEffect = new ForceShieldEffect(Weapons.WeaponSettings.Barrier);
                    DicEffectByForceShield.Add(ActiveShield, ActiveEffect);
                }

                ActiveEffect.Update(ActiveShield, Effects, DeltaTime);
            }

            ListGoneForceShield.Clear();
            foreach (KeyValuePair<ForceShield, ForceShieldEffect> ShownShield in DicEffectByForceShield)
            {
                if (!Weapons.ForceShields.ListForceShield.Contains(ShownShield.Key))
                {
                    ShownShield.Value.Remove(Effects);
                    ListGoneForceShield.Add(ShownShield.Key);
                }
            }

            foreach (ForceShield GoneShield in ListGoneForceShield)
            {
                DicEffectByForceShield.Remove(GoneShield);
            }
        }
    }
}
