using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shots in a weapon that has to be loaded, and what it takes to make the next one ready. All of them are there when a fight starts.
    public sealed class WeaponLoad
    {
        // Barrels: each can be fired at once and is reloaded by itself, as the only one of most weapons. RotatingBarrels: the same, but the next one must be turned into place.
        // Magazine: it holds all the shots, and is replaced once they are gone.
        public enum ShotStorages { Barrels, RotatingBarrels, Magazine }

        // A weapon that takes a minute to reload isn't reloaded during a fight.
        private const int ActionsInMinute = 30;

        private readonly Weapon LoadedWeapon;
        public ShotStorages ShotStorage;
        public int ShotCapacity = 1;
        // The actions to replace an empty magazine. The Reload of the weapon is what each shot takes, from its barrel or from the magazine in place.
        public int MagazineReloadActions;
        // One Strike can fire all the barrels.
        public bool FiresAllBarrels;
        private int SpentShots;
        // The last shot left nothing ready to fire.
        private bool NeedsNextShot;
        private int ReloadActionsDone;
        // Its holder spent an action to reload it since its turn started.
        public bool ReloadedThisTurn;

        public WeaponLoad(Weapon LoadedWeapon)
        {
            this.LoadedWeapon = LoadedWeapon;
        }

        private WeaponLoad(WeaponLoad SourceLoad)
            : this(SourceLoad.LoadedWeapon)
        {
            ShotStorage = SourceLoad.ShotStorage;
            ShotCapacity = SourceLoad.ShotCapacity;
            MagazineReloadActions = SourceLoad.MagazineReloadActions;
            FiresAllBarrels = SourceLoad.FiresAllBarrels;
            SpentShots = SourceLoad.SpentShots;
            NeedsNextShot = SourceLoad.NeedsNextShot;
            ReloadActionsDone = SourceLoad.ReloadActionsDone;
        }

        // False for a weapon that is always ready, as a bow, whose arrow is drawn with the Strike.
        public bool HasLimitedShots()
        {
            LoadedWeapon.EnsureTraits();
            return LoadedWeapon.Reload > 0 || ShotStorage == ShotStorages.Magazine;
        }

        public bool IsReady()
        {
            return !NeedsNextShot;
        }

        public bool CanFireAllBarrels()
        {
            LoadedWeapon.EnsureTraits();
            return FiresAllBarrels && SpentShots == 0;
        }

        public void Fire(bool UsesAllBarrels)
        {
            if (!HasLimitedShots())
            {
                return;
            }

            SpentShots++;
            if (UsesAllBarrels)
            {
                SpentShots = ShotCapacity;
            }

            NeedsNextShot = SpentShots >= ShotCapacity || ShotStorage == ShotStorages.RotatingBarrels || (ShotStorage == ShotStorages.Magazine && LoadedWeapon.Reload > 0);
        }

        public bool CanTurnBarrel()
        {
            return ShotStorage == ShotStorages.RotatingBarrels && NeedsNextShot && SpentShots < ShotCapacity;
        }

        public void TurnBarrel()
        {
            NeedsNextShot = false;
        }

        public bool CanReload()
        {
            bool HasEmptyBarrel = ShotStorage != ShotStorages.Magazine && SpentShots > 0;
            return (NeedsNextShot || HasEmptyBarrel) && GetReloadActions() < ActionsInMinute;
        }

        // The actions to load the next shot, or the magazine once it is empty.
        private int GetReloadActions()
        {
            if (ShotStorage == ShotStorages.Magazine && SpentShots >= ShotCapacity)
            {
                return MagazineReloadActions;
            }

            return LoadedWeapon.Reload;
        }

        public int GetReloadActionsLeft()
        {
            return GetReloadActions() - ReloadActionsDone;
        }

        // One action spent to reload it.
        public void Reload()
        {
            ReloadActionsDone++;
            ReloadedThisTurn = true;
            if (GetReloadActionsLeft() <= 0)
            {
                FinishReload();
            }
        }

        public void FinishReload()
        {
            ReloadActionsDone = 0;
            if (ShotStorage != ShotStorages.Magazine)
            {
                SpentShots = Math.Max(0, SpentShots - 1);
                NeedsNextShot = false;
                return;
            }

            // A new magazine is in place: a weapon that takes an action for each shot still has to load the first one.
            NeedsNextShot = SpentShots >= ShotCapacity && LoadedWeapon.Reload > 0;
            if (SpentShots >= ShotCapacity)
            {
                SpentShots = 0;
            }
        }

        public void Refill()
        {
            SpentShots = 0;
            NeedsNextShot = false;
            ReloadActionsDone = 0;
            ReloadedThisTurn = false;
        }

        // How many times it can be fired with that many actions, those spent to load it included.
        public int CountShots(int Actions, bool CanBeReloaded)
        {
            WeaponLoad ExpectedLoad = new WeaponLoad(this);
            int Shots = 0;
            for (int A = 0; A < Actions; A++)
            {
                if (ExpectedLoad.IsReady())
                {
                    ExpectedLoad.Fire(false);
                    Shots++;
                }
                else if (ExpectedLoad.CanTurnBarrel())
                {
                    ExpectedLoad.TurnBarrel();
                }
                else if (CanBeReloaded && ExpectedLoad.CanReload())
                {
                    ExpectedLoad.Reload();
                }
                else
                {
                    return Shots;
                }
            }

            return Shots;
        }

        // What is left in the weapon, for the turn menu. Empty for a weapon that is always ready.
        public string GetDescription()
        {
            if (!HasLimitedShots())
            {
                return string.Empty;
            }

            string ShotsLeft = ShotCapacity - SpentShots + " of " + ShotCapacity + " shots left";
            if (NeedsNextShot)
            {
                return "Not ready to fire: " + ShotsLeft + ".";
            }

            return "Ready to fire: " + ShotsLeft + ".";
        }
    }
}
