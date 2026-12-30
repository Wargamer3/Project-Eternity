using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user draws the weapons it carries that it chose for its features, all at once.
    public sealed class SpellWeaponsDraw : SpellDeed
    {
        private readonly List<string> ListChoiceName;

        public SpellWeaponsDraw(List<string> ListChoiceName)
        {
            this.ListChoiceName = ListChoiceName;
        }

        public override bool CanAct(PlayerCharacter SpellUser, string Choice)
        {
            foreach (Weapon ChosenWeapon in GetWeapons(SpellUser))
            {
                if (CarriedWeapons.CanDraw(SpellUser, ChosenWeapon, WeaponGrip.CountUsableHands(SpellUser)))
                {
                    return true;
                }
            }

            return false;
        }

        public override void Act(ActiveSpell DoingSpell)
        {
            PlayerCharacter SpellUser = DoingSpell.SpellUser;
            foreach (Weapon ChosenWeapon in GetWeapons(SpellUser))
            {
                int UsableHands = WeaponGrip.CountUsableHands(SpellUser);
                if (CarriedWeapons.CanDraw(SpellUser, ChosenWeapon, UsableHands))
                {
                    CarriedWeapons.Draw(SpellUser, ChosenWeapon, UsableHands);
                    SpellUser.Logs.AddLog(SpellUser.Name + " draws " + ChosenWeapon.Name + ".");
                }
            }
        }

        // One for each choice, among those it doesn't hold.
        private List<Weapon> GetWeapons(PlayerCharacter SpellUser)
        {
            List<Weapon> ListChosenWeapon = new List<Weapon>();
            foreach (string ChoiceName in ListChoiceName)
            {
                foreach (Weapon CarriedWeapon in CarriedWeapons.GetPutAwayWeapons(SpellUser))
                {
                    bool IsChosen = string.Equals(CarriedWeapon.GetBaseWeaponPath(), SpellUser.GetLevelUpSelection(ChoiceName), StringComparison.OrdinalIgnoreCase);
                    if (IsChosen && !ListChosenWeapon.Contains(CarriedWeapon))
                    {
                        ListChosenWeapon.Add(CarriedWeapon);
                        break;
                    }
                }
            }

            return ListChosenWeapon;
        }
    }
}
