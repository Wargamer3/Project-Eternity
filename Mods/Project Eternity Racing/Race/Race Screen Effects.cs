using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Chooses the screen materials the watched ship sees each frame, as Fatal Inertia drives its FIPostProcessManager for the local player
    /// (addresses in the Xbox 360 executable):
    /// the speed blur is always shown, its opacity the ship's speed times 8.64e-5, 0 once the ship has finished (82CDC5D0);
    /// a time dilator shows its material to every ship, the opacities of the dilators added up to 1.4 at most (82C34518);
    /// an EMP blast shows its glitch while the camera is inside it, with the blast's opacity (82C3AF24);
    /// an air blast shows its tint to the ship that set it off, with the blast's opacity (82C4895C);
    /// a vampire spear's first hook shows the vampire material for the rest of the race, its opacity the drain's post-process share (82C5A650);
    /// a knockout warning shows its material while it lasts, its opacity rising from 0 to 1 and falling back over each second the ship has been warned (82CDC340).
    /// The ship explosion's material is never given an opacity past 0 and the boost rocket's only adds a motion blur the race does not draw: neither shows.
    /// </summary>
    public class RaceScreenEffects
    {
        private const float SpeedBlurOpacityPerSpeed = 8.64e-5f;
        private const float MaxTimeDilatorOpacity = 1.4f;

        private readonly RacingScreenMaterials ScreenMaterials;
        private readonly RaceWeapons Weapons;
        private readonly KnockoutRace ActiveKnockoutRace;
        private float KnockoutWarningTime = 0f;
        /// <summary>
        /// The knockout warning's pulse the watched ship sees, from 0 to 1 and back each second, 0 while it is not warned.
        /// </summary>
        public float KnockoutWarningOpacity { get; private set; } = 0f;

        /// <param name="ActiveKnockoutRace">The knockout race, or null in the other modes.</param>
        public RaceScreenEffects(RacingScreenMaterials ScreenMaterials, RaceWeapons Weapons, KnockoutRace ActiveKnockoutRace)
        {
            this.ScreenMaterials = ScreenMaterials;
            this.Weapons = Weapons;
            this.ActiveKnockoutRace = ActiveKnockoutRace;
        }

        /// <param name="CameraPosition">The camera's position in simulation units.</param>
        /// <param name="TutorialTimeDilatorOpacity">The time dilator material's opacity a training race's shown tip adds, one less the world's
        /// time dilation it sets, 0 in the other races.</param>
        public void Update(float DeltaTime, RaceProgress WatchedProgress, Vector3 CameraPosition, float TutorialTimeDilatorOpacity)
        {
            Vehicule WatchedShip = WatchedProgress.Ship;
            UpdateSpeedBlur(WatchedProgress);
            UpdateTimeDilator(TutorialTimeDilatorOpacity);
            UpdateEMPGlitch(CameraPosition);
            UpdateAirBlast(WatchedShip);
            UpdateVampire(WatchedShip);
            UpdateKnockoutWarning(DeltaTime, WatchedProgress);
        }

        private void UpdateSpeedBlur(RaceProgress WatchedProgress)
        {
            if (WatchedProgress.IsFinished)
            {
                ScreenMaterials.Show(RacingScreenMaterials.Materials.SpeedBlur, 0f);
                return;
            }

            ScreenMaterials.Show(RacingScreenMaterials.Materials.SpeedBlur, WatchedProgress.Ship.Simulation.PhysicsState.LinearVelocityMagnitude * SpeedBlurOpacityPerSpeed);
        }

        private void UpdateTimeDilator(float TutorialTimeDilatorOpacity)
        {
            if (Weapons.TimeDilators.ListTimeDilator.Count == 0 && TutorialTimeDilatorOpacity <= 0f)
            {
                ScreenMaterials.Hide(RacingScreenMaterials.Materials.TimeDilator);
                return;
            }

            float Opacity = TutorialTimeDilatorOpacity;
            foreach (TimeDilator ActiveTimeDilator in Weapons.TimeDilators.ListTimeDilator)
            {
                Opacity += ActiveTimeDilator.GetScreenOpacity();
            }

            ScreenMaterials.Show(RacingScreenMaterials.Materials.TimeDilator, Math.Min(Opacity, MaxTimeDilatorOpacity));
        }

        private void UpdateEMPGlitch(Vector3 CameraPosition)
        {
            bool IsInBlast = false;
            float Opacity = 0f;
            foreach (EMPBlast ActiveEMPBlast in Weapons.EMPs.ListEMPBlast)
            {
                if (ActiveEMPBlast.IsInBlast(CameraPosition))
                {
                    IsInBlast = true;
                    Opacity += ActiveEMPBlast.Opacity;
                }
            }

            if (IsInBlast)
            {
                ScreenMaterials.Show(RacingScreenMaterials.Materials.EMPGlitch, Opacity);
            }
            else
            {
                ScreenMaterials.Hide(RacingScreenMaterials.Materials.EMPGlitch);
            }
        }

        private void UpdateAirBlast(Vehicule WatchedShip)
        {
            if (Weapons.AirBlasts.HasBlastOwnedBy(WatchedShip))
            {
                ScreenMaterials.Show(RacingScreenMaterials.Materials.AirBlast, Weapons.AirBlasts.GetScreenOpacity(WatchedShip));
            }
            else
            {
                ScreenMaterials.Hide(RacingScreenMaterials.Materials.AirBlast);
            }
        }

        private void UpdateVampire(Vehicule WatchedShip)
        {
            if (WatchedShip.Drain.DrainingVampire != null)
            {
                ScreenMaterials.Show(RacingScreenMaterials.Materials.Vampire, WatchedShip.Drain.GetPostProcessShare());
            }
        }

        private void UpdateKnockoutWarning(float DeltaTime, RaceProgress WatchedProgress)
        {
            if (ActiveKnockoutRace == null)
            {
                return;
            }

            if (!ActiveKnockoutRace.ListWarnedProgress.Contains(WatchedProgress))
            {
                ScreenMaterials.Hide(RacingScreenMaterials.Materials.KnockoutWarning);
                KnockoutWarningOpacity = 0f;
                return;
            }

            KnockoutWarningTime += DeltaTime;
            float WarningSecond = KnockoutWarningTime - MathF.Floor(KnockoutWarningTime);
            KnockoutWarningOpacity = 1f - Math.Abs(WarningSecond * 2f - 1f);
            ScreenMaterials.Show(RacingScreenMaterials.Materials.KnockoutWarning, KnockoutWarningOpacity);
        }
    }
}
