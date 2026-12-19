using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scenery;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The particle systems of a ship's damage, as the original's vehicle attaches them to itself (its damage update 82C706D0, its hit effect 82C621E8
    /// and its magnet count 82C59E00 and 82C5A070 in the Xbox 360 executable).
    /// The damage smoke starts as the ship turns medium damaged, scaled to twice the damage share, and its scale follows the share while the ship stays
    /// medium damaged; the extreme damage electricity starts as the ship turns high damaged. Both stop as a repair starts or as the ship explodes,
    /// their particles living out their lives. The original also sets four smoke parameters by names its vehicle leaves empty, so the smoke keeps its own values.
    /// The magnet electricity plays while magnets are stuck to the ship, its count parameter set to their number, at most nine.
    /// An EMP or a blast that hits the ship plays its system once. The smoke follows its socket, the others the ship's origin.
    /// </summary>
    public class ShipDamageEffects
    {
        private readonly ShipEffectSettings Settings;
        /// <summary>
        /// The weapon and EMP hits that play on the ship, until they are done.
        /// </summary>
        private readonly List<SceneryParticleSystem> ListWeaponHitSystem;
        private readonly List<SceneryParticleSystem> ListEMPHitSystem;
        private SceneryParticleSystem SmokeSystem;
        private float SmokeScale;
        private SceneryParticleSystem ExtremeSystem;
        private SceneryParticleSystem MagnetSystem;
        private ShipDamage.DamageStates ShownDamageState;
        private int ShownMagnetStage;

        public ShipDamageEffects(ShipEffectSettings Settings)
        {
            this.Settings = Settings;
            ListWeaponHitSystem = new List<SceneryParticleSystem>();
            ListEMPHitSystem = new List<SceneryParticleSystem>();
            ShownDamageState = ShipDamage.DamageStates.NoDamage;
        }

        /// <summary>
        /// Starts and stops the damage systems as the ship's damage state changes, and moves them with the ship.
        /// </summary>
        public void UpdateDamage(RaceEffects Effects, ShipDamage Damage, Matrix SmokeToSimulation, Matrix BodyToSimulation, float DeltaTime)
        {
            if (Damage.State != ShownDamageState)
            {
                ShowDamageState(Effects, Damage, SmokeToSimulation, BodyToSimulation);
                ShownDamageState = Damage.State;
            }
            else if (Damage.State == ShipDamage.DamageStates.MediumDamage)
            {
                SmokeScale = Damage.GetDamageShare();
            }

            if (SmokeSystem != null)
            {
                SmokeSystem.MoveTo(GetScaledComponent(SmokeToSimulation, SmokeScale), DeltaTime);
            }

            if (ExtremeSystem != null)
            {
                ExtremeSystem.MoveTo(BodyToSimulation, DeltaTime);
            }
        }

        /// <summary>
        /// Plays the magnet electricity while magnets are stuck to the ship, its count parameter set to their number as it changes.
        /// </summary>
        public void UpdateMagnets(RaceEffects Effects, int MagnetStage, Matrix BodyToSimulation, float DeltaTime)
        {
            if (MagnetStage != ShownMagnetStage)
            {
                ShowMagnetStage(Effects, MagnetStage, BodyToSimulation);
                ShownMagnetStage = MagnetStage;
            }

            if (MagnetSystem != null)
            {
                MagnetSystem.MoveTo(BodyToSimulation, DeltaTime);
            }
        }

        /// <summary>
        /// Plays the weapon hit once on the ship, at the weapon hit's scale.
        /// </summary>
        public void PlayWeaponHit(RaceEffects Effects, Matrix BodyToSimulation)
        {
            AddHit(ListWeaponHitSystem, Effects.PlaySystem(Settings.WeaponHitEffect, GetScaledComponent(BodyToSimulation, Settings.WeaponHitScale)));
        }

        /// <summary>
        /// Plays the EMP hit once on the ship, at the ship's scale.
        /// </summary>
        public void PlayEMPHit(RaceEffects Effects, Matrix BodyToSimulation)
        {
            AddHit(ListEMPHitSystem, Effects.PlaySystem(Settings.EMPDamageEffect, BodyToSimulation));
        }

        /// <summary>
        /// Moves the hits still playing with the ship.
        /// </summary>
        public void MoveHits(Matrix BodyToSimulation, float DeltaTime)
        {
            MoveHits(ListWeaponHitSystem, GetScaledComponent(BodyToSimulation, Settings.WeaponHitScale), DeltaTime);
            MoveHits(ListEMPHitSystem, BodyToSimulation, DeltaTime);
        }

        private static void AddHit(List<SceneryParticleSystem> ListHitSystem, SceneryParticleSystem HitSystem)
        {
            if (HitSystem != null)
            {
                ListHitSystem.Add(HitSystem);
            }
        }

        private static void MoveHits(List<SceneryParticleSystem> ListHitSystem, Matrix HitToSimulation, float DeltaTime)
        {
            for (int H = ListHitSystem.Count - 1; H >= 0; --H)
            {
                if (ListHitSystem[H].IsFinished())
                {
                    ListHitSystem.RemoveAt(H);
                }
                else
                {
                    ListHitSystem[H].MoveTo(HitToSimulation, DeltaTime);
                }
            }
        }

        private void ShowDamageState(RaceEffects Effects, ShipDamage Damage, Matrix SmokeToSimulation, Matrix BodyToSimulation)
        {
            switch (Damage.State)
            {
                case ShipDamage.DamageStates.MediumDamage:
                    SmokeScale = 2f * Damage.GetDamageShare();
                    if (SmokeSystem == null)
                    {
                        SmokeSystem = Effects.StartSystem(Settings.DamageSmokeEffect, GetScaledComponent(SmokeToSimulation, SmokeScale));
                    }

                    break;

                case ShipDamage.DamageStates.HighDamage:
                    if (ExtremeSystem == null)
                    {
                        ExtremeSystem = Effects.StartSystem(Settings.ExtremeDamageEffect, BodyToSimulation);
                    }

                    break;

                case ShipDamage.DamageStates.Repairing:
                case ShipDamage.DamageStates.Sploded:
                    ReleaseDamageSystems(Effects);
                    break;
            }
        }

        private void ReleaseDamageSystems(RaceEffects Effects)
        {
            if (SmokeSystem != null)
            {
                Effects.ReleaseSystem(SmokeSystem);
                SmokeSystem = null;
            }

            if (ExtremeSystem != null)
            {
                Effects.ReleaseSystem(ExtremeSystem);
                ExtremeSystem = null;
            }
        }

        private void ShowMagnetStage(RaceEffects Effects, int MagnetStage, Matrix BodyToSimulation)
        {
            if (MagnetStage == 0)
            {
                if (MagnetSystem != null)
                {
                    Effects.ReleaseSystem(MagnetSystem);
                    MagnetSystem = null;
                }

                return;
            }

            if (MagnetSystem == null)
            {
                MagnetSystem = Effects.StartSystem(Settings.MagnetDamageEffect, BodyToSimulation);
                if (MagnetSystem == null)
                {
                    return;
                }

                if (!string.IsNullOrEmpty(Settings.MagnetColorParameter))
                {
                    MagnetSystem.SetParameter(Settings.MagnetColorParameter, Settings.GetMagnetColor());
                }
            }

            if (!string.IsNullOrEmpty(Settings.MagnetCountParameter))
            {
                float MagnetCount = MagnetStage;
                MagnetSystem.SetParameter(Settings.MagnetCountParameter, MagnetCount);
            }
        }

        /// <summary>
        /// The component's frame with its axes scaled, as the original scales a particle component.
        /// </summary>
        public static Matrix GetScaledComponent(Matrix ComponentToSimulation, float ComponentScale)
        {
            Matrix ScaledComponent = ComponentToSimulation;
            ScaledComponent.Right = ComponentToSimulation.Right * ComponentScale;
            ScaledComponent.Up = ComponentToSimulation.Up * ComponentScale;
            ScaledComponent.Backward = ComponentToSimulation.Backward * ComponentScale;
            return ScaledComponent;
        }
    }
}
