using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Shoots with a bow, a crossbow, a gun or a sling in an action fight: the shot flies to its target, which can dodge it, and a weapon that has to be loaded is loaded before the next one.
    public static class ActionShot
    {
        // Target: null without a foe in sight. False when nothing was shot or loaded: LastResult of the fight says why.
        public static bool Shoot(OverworldEncounter Encounter, PlayerCharacter Shooter, Weapon ShootingWeapon, PlayerCharacter Target)
        {
            ActionFighter Fighter = Encounter.Action.GetFighter(Shooter);
            if (!Fighter.CanPerform())
            {
                return false;
            }

            if (!ShootingWeapon.Load.IsReady())
            {
                return Reload(Encounter, Fighter, ShootingWeapon);
            }

            if (Target == null)
            {
                Encounter.Fight.LastResult = "No target in sight.";
                return false;
            }

            if (!Encounter.StartShotInAction(Shooter, Target, ShootingWeapon))
            {
                return false;
            }

            Fighter.PerformShot(Target);
            return true;
        }

        private static bool Reload(OverworldEncounter Encounter, ActionFighter Fighter, Weapon EmptyWeapon)
        {
            if (EmptyWeapon.Load.CanTurnBarrel())
            {
                EmptyWeapon.Load.TurnBarrel();
                return false;
            }

            if (!EmptyWeapon.Load.CanReload() || !WeaponLoading.HasHandToReload(Encounter.Fight, Fighter.Combatant, EmptyWeapon))
            {
                Encounter.Fight.LastResult = "The " + EmptyWeapon.Name + " can't be loaded now.";
                return false;
            }

            SpellWeaponHandling.ReloadHeldWeapon(Encounter.Fight, Fighter.Combatant, EmptyWeapon);
            Fighter.PerformShot(null);
            return true;
        }

        // The weapon the combatant shoots with. Null when it holds none.
        public static Weapon GetWeapon(PlayerCharacter Combatant)
        {
            foreach (Weapon HeldWeapon in FightRoll.WeaponsOf(Combatant))
            {
                if (HeldWeapon.WeaponType == Weapon.WeaponTypes.Range && !CarriedWeapons.GetPutAwayWeapons(Combatant).Contains(HeldWeapon))
                {
                    return HeldWeapon;
                }
            }

            return null;
        }
    }
}
