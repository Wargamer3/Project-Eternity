using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The sounds of one ship, as the original's vehicle updates them every tick. The engine loops start with the race and run until it ends,
    /// only their parameters changing: the ship a local player drives plays the full set, any other the simple set.
    /// Every ship plays its brake boost loop while a charge is held or spent, and its boost again each time a charge is let go.
    /// It plays its overheat, reignition, roll and reset sounds as they happen, its critical damage loop while badly damaged,
    /// its explosion as it explodes, and its magnet loop while magnets hold it. Its player hears a single award of exactly 100 combat points.
    /// Each collision effect plays, where the contact is, the sounds the hit scenery material gives the ship's impact type, or the hit ship's sound for a hit by a ship.
    /// The one-shot sounds, the sound other ships make hitting this one and the scenery's impact sounds for this ship are loaded with the race.
    /// </summary>
    public class ShipSounds
    {
        /// <summary>
        /// Each attached magnet adds this to the magnet loop's pitch and volume value, up to 1.
        /// </summary>
        private const float MagnetSoundShare = 0.1f;

        public readonly RaceProgress ShipProgress;
        private readonly Vehicule Ship;
        private readonly ShipSoundSettings Settings;
        private readonly RaceSounds Sounds;
        private readonly RaceSound EngineSpeed;
        private readonly RaceSound EngineSpeedSimple;
        private readonly RaceSound EngineThrust;
        private readonly RaceSound EngineThrustSimple;
        private readonly RaceSound EngineHover;
        private readonly RaceSound Strafe;
        private readonly RaceSound WingSpeedLeft;
        private readonly RaceSound WingSpeedRight;
        private readonly RaceSound BrakeBoostCharging;
        private readonly RaceSound BrakeBoost;
        private readonly RaceSound CriticalDamage;
        private readonly RaceSound MagnetAttached;
        private int LastBrakeBoostActivationCount;
        private int LastOverheatCount;
        private int LastReignitionCount;
        private int LastBarrelRollCount;
        private int LastResetStartCount;
        private int LastResetTeleportCount;
        private int LastFailedResetCount;
        private int LastHundredPointAwardCount;
        private int LastMagnetCount;
        private int LastCollisionEffectCount;
        private ShipDamage.DamageStates LastDamageState;

        public ShipSounds(RaceProgress ShipProgress, ShipSoundSettings Settings, RaceSounds Sounds, List<SceneryPhysicalMaterial> ListSceneryMaterial)
        {
            this.ShipProgress = ShipProgress;
            this.Settings = Settings;
            this.Sounds = Sounds;

            Ship = ShipProgress.Ship;
            EngineSpeed = Sounds.CreateSound(Settings.EngineSpeedSound);
            EngineSpeedSimple = Sounds.CreateSound(Settings.EngineSpeedSimpleSound);
            EngineThrust = Sounds.CreateSound(Settings.EngineThrustSound);
            EngineThrustSimple = Sounds.CreateSound(Settings.EngineThrustSimpleSound);
            EngineHover = Sounds.CreateSound(Settings.EngineHoverSound);
            Strafe = Sounds.CreateSound(Settings.StrafeSound);
            WingSpeedLeft = Sounds.CreateSound(Settings.WingSpeedLeftSound);
            WingSpeedRight = Sounds.CreateSound(Settings.WingSpeedRightSound);
            BrakeBoostCharging = Sounds.CreateSound(Settings.BrakeBoostChargingSound);
            BrakeBoost = Sounds.CreateSound(Settings.BrakeBoostSound);
            CriticalDamage = Sounds.CreateSound(Settings.CriticalDamageSound);
            MagnetAttached = Sounds.CreateSound(Settings.MagnetAttachedSound);

            ShipSimulation Simulation = Ship.Simulation;
            LastBrakeBoostActivationCount = Simulation.BrakeBoostActivationCount;
            LastOverheatCount = Simulation.OverheatCount;
            LastReignitionCount = Simulation.ReignitionCount;
            LastBarrelRollCount = Simulation.BarrelRollCount;
            LastResetStartCount = ShipProgress.ResetStartCount;
            LastResetTeleportCount = ShipProgress.ResetTeleportCount;
            LastFailedResetCount = ShipProgress.FailedResetCount;
            LastHundredPointAwardCount = ShipProgress.HundredPointAwardCount;
            LastMagnetCount = Simulation.ListAttachedMagnet.Count;
            LastCollisionEffectCount = Simulation.CollisionEffects.EffectCount;
            LastDamageState = Simulation.Damage.State;
            LoadOneShotSounds(ListSceneryMaterial);
        }

        /// <summary>
        /// The loops are loaded as they are created; these play once.
        /// </summary>
        private void LoadOneShotSounds(List<SceneryPhysicalMaterial> ListSceneryMaterial)
        {
            Sounds.LoadSound(Settings.OverheatSound);
            Sounds.LoadSound(Settings.ReignitionSound);
            Sounds.LoadSound(Settings.RollSound);
            Sounds.LoadSound(Settings.ResetDisassemblySound);
            Sounds.LoadSound(Settings.ResetReassemblySound);
            Sounds.LoadSound(Settings.ResetFailedSound);
            Sounds.LoadSound(Settings.ExplosionSound);
            Sounds.LoadSound(Settings.CombatPoints100Sound);
            Sounds.LoadSound(Ship.ImpactSettings.HitByShipSound);

            string ImpactType = Ship.ImpactSettings.ImpactType;
            foreach (SceneryPhysicalMaterial SceneryMaterial in ListSceneryMaterial)
            {
                if (SceneryMaterial.HasImpactSounds(ImpactType))
                {
                    foreach (string ImpactSoundFilePath in SceneryMaterial.GetImpactSounds(ImpactType))
                    {
                        Sounds.Device.LoadCue(ImpactSoundFilePath);
                    }
                }
            }
        }

        /// <summary>
        /// IsDrivenByLocalPlayer is set while a player of this machine drives the ship, before a bot takes it over at the finish.
        /// </summary>
        public void Update(bool IsDrivenByLocalPlayer)
        {
            ShipSimulation Simulation = Ship.Simulation;
            ShipSoundLevels Levels = Simulation.SoundLevels;
            Vector3 ShipVelocity = RaceSounds.ToXna(Simulation.PhysicsState.LinearVelocity);
            Vector3 ShipLocation = RaceSounds.ToXna(Simulation.PhysicsState.Position);
            Vector3 SpeedLocation = Ship.GetSocketSimulationLocation(Settings.EngineSpeedSocket);
            Vector3 ThrustLocation = Ship.GetSocketSimulationLocation(Settings.EngineThrustSocket);

            EngineSpeed.MoveTo(SpeedLocation, ShipVelocity);
            EngineSpeedSimple.MoveTo(SpeedLocation, ShipVelocity);
            EngineThrust.MoveTo(ThrustLocation, ShipVelocity);
            EngineThrustSimple.MoveTo(ThrustLocation, ShipVelocity);
            BrakeBoostCharging.MoveTo(ThrustLocation, ShipVelocity);
            BrakeBoost.MoveTo(ThrustLocation, ShipVelocity);
            WingSpeedLeft.MoveTo(Ship.GetSocketSimulationLocation(Settings.WingSpeedLeftSocket), ShipVelocity);
            WingSpeedRight.MoveTo(Ship.GetSocketSimulationLocation(Settings.WingSpeedRightSocket), ShipVelocity);
            EngineHover.MoveTo(ShipLocation, ShipVelocity);
            Strafe.MoveTo(ShipLocation, ShipVelocity);
            CriticalDamage.MoveTo(ShipLocation, ShipVelocity);
            MagnetAttached.MoveTo(ShipLocation, ShipVelocity);

            if (IsDrivenByLocalPlayer)
            {
                SetPitchVolume(EngineHover, Levels.Hover);
                SetPitchVolume(WingSpeedLeft, Levels.Speed);
                SetPitchVolume(WingSpeedRight, Levels.Speed);
                Strafe.SetParameter(Settings.StrafeParameter, Levels.Strafe);
                Strafe.Play();
                SetPitchVolume(EngineSpeed, Levels.Speed);
                SetPitchVolume(EngineThrust, Levels.Thrust);
                EngineThrust.SetParameter(Settings.DirectThrustParameter, Levels.DirectThrust);
                EngineSpeedSimple.Stop();
                EngineThrustSimple.Stop();
            }
            else
            {
                SetPitchVolume(EngineSpeedSimple, Levels.Speed);
                SetPitchVolume(EngineThrustSimple, Levels.Thrust);
                EngineThrustSimple.SetParameter(Settings.DirectThrustParameter, Levels.DirectThrust);
                EngineSpeed.Stop();
                EngineThrust.Stop();
                EngineHover.Stop();
                WingSpeedLeft.Stop();
                WingSpeedRight.Stop();
                Strafe.Stop();
            }

            if (Levels.BrakeBoost > 0f)
            {
                SetPitchVolume(BrakeBoostCharging, Levels.BrakeBoost);
            }
            else
            {
                BrakeBoostCharging.Stop();
            }

            if (Simulation.BrakeBoostActivationCount != LastBrakeBoostActivationCount)
            {
                LastBrakeBoostActivationCount = Simulation.BrakeBoostActivationCount;
                BrakeBoost.Stop();
                SetPitchVolume(BrakeBoost, Levels.BrakeBoost);
            }

            UpdateMoves(ShipLocation);
            UpdateDamage(ShipLocation);
            UpdateCollisions();
        }

        /// <summary>
        /// Stops the loops as the race ends.
        /// </summary>
        public void Stop()
        {
            EngineSpeed.Stop();
            EngineSpeedSimple.Stop();
            EngineThrust.Stop();
            EngineThrustSimple.Stop();
            EngineHover.Stop();
            Strafe.Stop();
            WingSpeedLeft.Stop();
            WingSpeedRight.Stop();
            BrakeBoostCharging.Stop();
            BrakeBoost.Stop();
            CriticalDamage.Stop();
            MagnetAttached.Stop();
        }

        private void UpdateMoves(Vector3 ShipLocation)
        {
            ShipSimulation Simulation = Ship.Simulation;
            if (Simulation.OverheatCount != LastOverheatCount)
            {
                LastOverheatCount = Simulation.OverheatCount;
                Sounds.PlayFromShip(Settings.OverheatSound, Ship, ShipLocation);
            }

            if (Simulation.ReignitionCount != LastReignitionCount)
            {
                LastReignitionCount = Simulation.ReignitionCount;
                Sounds.PlayFromShip(Settings.ReignitionSound, Ship, ShipLocation);
            }

            if (Simulation.BarrelRollCount != LastBarrelRollCount)
            {
                LastBarrelRollCount = Simulation.BarrelRollCount;
                Sounds.PlayFromShip(Settings.RollSound, Ship, ShipLocation);
            }

            if (ShipProgress.ResetStartCount != LastResetStartCount)
            {
                LastResetStartCount = ShipProgress.ResetStartCount;
                Sounds.PlayFromShip(Settings.ResetDisassemblySound, Ship, ShipLocation);
            }

            if (ShipProgress.ResetTeleportCount != LastResetTeleportCount)
            {
                LastResetTeleportCount = ShipProgress.ResetTeleportCount;
                Sounds.PlayFromShip(Settings.ResetReassemblySound, Ship, ShipLocation);
            }

            if (ShipProgress.FailedResetCount != LastFailedResetCount)
            {
                LastFailedResetCount = ShipProgress.FailedResetCount;
                Sounds.PlayFromShip(Settings.ResetFailedSound, Ship, ShipLocation);
            }

            if (ShipProgress.HundredPointAwardCount != LastHundredPointAwardCount)
            {
                LastHundredPointAwardCount = ShipProgress.HundredPointAwardCount;
                if (!ShipProgress.IsBot)
                {
                    Sounds.PlayFromShip(Settings.CombatPoints100Sound, Ship, ShipLocation);
                }
            }
        }

        /// <summary>
        /// The original plays a collision's sounds for everyone, at the contact, with the impact's intensity.
        /// </summary>
        private void UpdateCollisions()
        {
            ShipCollisionEffects CollisionEffects = Ship.Simulation.CollisionEffects;
            if (CollisionEffects.EffectCount == LastCollisionEffectCount)
            {
                return;
            }

            LastCollisionEffectCount = CollisionEffects.EffectCount;
            ShipCollisionEffect LastEffect = CollisionEffects.LastEffect;
            Vector3 EffectLocation = RaceSounds.ToXna(LastEffect.Location);
            string ImpactType = Ship.ImpactSettings.ImpactType;
            if (LastEffect.HitMaterial != null && LastEffect.HitMaterial.HasImpactSounds(ImpactType))
            {
                foreach (string ImpactSoundFilePath in LastEffect.HitMaterial.GetImpactSounds(ImpactType))
                {
                    Sounds.PlayImpactAt(Sounds.Device.LoadCue(ImpactSoundFilePath), EffectLocation, LastEffect.Intensity);
                }
            }
            else if (LastEffect.HitShip != null && LastEffect.HitShip.ImpactSettings.HitByShipSound.Length > 0)
            {
                Sounds.PlayImpactAt(Sounds.GetCue(LastEffect.HitShip.ImpactSettings.HitByShipSound), EffectLocation, LastEffect.Intensity);
            }
        }

        /// <summary>
        /// The critical damage loop plays while the damage is high, and the explosion as the ship is blown up. The magnet loop follows the magnets attached.
        /// </summary>
        private void UpdateDamage(Vector3 ShipLocation)
        {
            ShipSimulation Simulation = Ship.Simulation;
            ShipDamage.DamageStates DamageState = Simulation.Damage.State;
            if (DamageState != LastDamageState)
            {
                LastDamageState = DamageState;
                if (DamageState == ShipDamage.DamageStates.HighDamage)
                {
                    CriticalDamage.Play();
                }
                else
                {
                    CriticalDamage.Stop();
                }

                if (DamageState == ShipDamage.DamageStates.Sploded)
                {
                    Sounds.PlayFromShip(Settings.ExplosionSound, Ship, ShipLocation);
                }
            }

            int MagnetCount = Simulation.ListAttachedMagnet.Count;
            if (MagnetCount != LastMagnetCount)
            {
                LastMagnetCount = MagnetCount;
                if (MagnetCount == 0)
                {
                    MagnetAttached.Stop();
                }
                else
                {
                    SetPitchVolume(MagnetAttached, Math.Clamp(MagnetCount * MagnetSoundShare, 0f, 1f));
                }
            }
        }

        /// <summary>
        /// The original's SetPitchVolume: the same value for the pitch and volume parameters, then the loop plays if it does not already.
        /// </summary>
        private void SetPitchVolume(RaceSound EngineSound, float Value)
        {
            EngineSound.SetParameter(Settings.PitchParameter, Value);
            EngineSound.SetParameter(Settings.VolumeParameter, Value);
            EngineSound.Play();
        }
    }
}
