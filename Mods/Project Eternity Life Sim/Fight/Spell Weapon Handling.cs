using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the spell user does with its weapons as part of a spell or an action: the one it draws to strike with, before its Strikes, and the one it reloads once it moved.
    public sealed class SpellWeaponHandling
    {
        // Null for a spell that draws none.
        public Weapon DrawnWeapon;
        public bool ReloadsWeapon;
        // The spell only has its user change what it holds, for the weapons chosen. They take the place of all it held when there are several.
        public bool SwapsWeapons;
        public readonly List<Weapon> ListSwappedWeapon;

        public SpellWeaponHandling()
        {
            ListSwappedWeapon = new List<Weapon>();
        }

        public void Clear()
        {
            DrawnWeapon = null;
            ReloadsWeapon = false;
            SwapsWeapons = false;
            ListSwappedWeapon.Clear();
        }

        public void DrawWeapon(Skirmish Fight, PlayerCharacter SpellUser)
        {
            if (DrawnWeapon == null || SpellUser.Combat.IsHoldingWeapon(DrawnWeapon))
            {
                return;
            }

            DrawCarriedWeapon(Fight, SpellUser, DrawnWeapon);
        }

        private static void DrawCarriedWeapon(Skirmish Fight, PlayerCharacter SpellUser, Weapon CarriedWeapon)
        {
            CombatLogLine DrawLine = new CombatLogLine().AddCombatant(SpellUser);
            foreach (Weapon PutAwayWeapon in CarriedWeapons.Draw(SpellUser, CarriedWeapon, AthleticsManeuverRules.CountFreeHands(Fight, SpellUser)))
            {
                DrawLine.AddText(" puts away ").AddAction(PutAwayWeapon.Name).AddText(" and");
            }

            Fight.Report(DrawLine.AddText(" draws ").AddAction(CarriedWeapon.Name).AddText("."));
        }

        public void SwapWeapons(Skirmish Fight, PlayerCharacter SpellUser)
        {
            if (ListSwappedWeapon.Count > 1)
            {
                foreach (Weapon HeldWeapon in SpellUser.Combat.GetHeldWeapons())
                {
                    if (!WeaponGrip.IsWorn(HeldWeapon))
                    {
                        SpellUser.Combat.ReleaseWeapon(HeldWeapon);
                        Fight.Report(new CombatLogLine().AddCombatant(SpellUser).AddText(" puts away ").AddAction(HeldWeapon.Name).AddText("."));
                    }
                }
            }

            foreach (Weapon SwappedWeapon in ListSwappedWeapon)
            {
                DrawCarriedWeapon(Fight, SpellUser, SwappedWeapon);
            }
        }

        // The weapon the character can reload now: the one that isn't ready to fire, or else one that lacks a shot. Null when it has none.
        public static Weapon GetWeaponToReload(Skirmish Fight, PlayerCharacter Holder)
        {
            Weapon LackingWeapon = null;
            foreach (Weapon HeldWeapon in Holder.Combat.GetHeldWeapons())
            {
                if (HeldWeapon.WeaponType != Weapon.WeaponTypes.Range || !HeldWeapon.Load.CanReload() || !WeaponLoading.HasHandToReload(Fight, Holder, HeldWeapon))
                {
                    continue;
                }

                if (!HeldWeapon.Load.IsReady())
                {
                    return HeldWeapon;
                }

                LackingWeapon = HeldWeapon;
            }

            return LackingWeapon;
        }

        // Why the spell user can't do it with what it holds. Empty when it can.
        public string GetError(PlayerCharacter SpellUser)
        {
            if (ReloadsWeapon && SpellUser.Combat.CombatEncounter != null && GetWeaponToReload(SpellUser.Combat.CombatEncounter.Fight, SpellUser) == null)
            {
                return "No weapon to reload.";
            }

            if (SwapsWeapons && ListSwappedWeapon.Count == 0)
            {
                return "No other weapon to draw.";
            }

            return string.Empty;
        }

        public void Reload(Skirmish Fight, PlayerCharacter SpellUser)
        {
            if (!ReloadsWeapon)
            {
                return;
            }

            Weapon EmptyWeapon = GetWeaponToReload(Fight, SpellUser);
            if (EmptyWeapon != null)
            {
                ReloadHeldWeapon(Fight, SpellUser, EmptyWeapon);
            }
        }

        // One action's worth of reloading. A weapon that takes several is loaded once all of them are spent.
        public static void ReloadHeldWeapon(Skirmish Fight, PlayerCharacter Holder, Weapon EmptyWeapon)
        {
            int ActionsAfter = EmptyWeapon.Load.GetReloadActionsLeft() - 1;
            EmptyWeapon.Load.Reload();
            Holder.Animation.PlayReload(EmptyWeapon);
            CombatLogLine ReloadLine = new CombatLogLine().AddCombatant(Holder).AddText(" reloads the ").AddAction(EmptyWeapon.Name);
            if (ActionsAfter > 0)
            {
                ReloadLine.AddText(": ").AddNumber(ActionsAfter).AddText(" more to go");
            }

            Fight.Report(ReloadLine.AddText("."));
        }
    }
}
