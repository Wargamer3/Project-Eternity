using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The images the spells of a creature keep in the fight.
    public static class SpellImages
    {
        public static List<PlayerCharacter> GetImagesOf(PlayerCharacter SpellUser)
        {
            List<PlayerCharacter> ListImage = new List<PlayerCharacter>();
            foreach (ActiveSpell OwnSpell in SpellUser.ActiveSpells.GetCastSpells())
            {
                foreach (PlayerCharacter Image in OwnSpell.ListSummoned)
                {
                    if (Image.Combat.IsImage && Image.CurrentHP > 0)
                    {
                        ListImage.Add(Image);
                    }
                }
            }

            return ListImage;
        }

        // An image of the spell user has the weapons and the shield it holds in hand: nobody tells them apart by that.
        public static void ShowEquipment(PlayerCharacter Image, PlayerCharacter SpellUser)
        {
            Image.Combat.Weapon = SpellUser.Combat.Weapon;
            Image.Combat.OtherWeapon = SpellUser.Combat.OtherWeapon;
            Image.Combat.HasShield = SpellUser.Combat.HasShield;
            Image.Combat.ShieldVisual = SpellUser.Combat.ShieldVisual;
            Image.Animation.PrepareWeaponClips();
        }
    }
}
