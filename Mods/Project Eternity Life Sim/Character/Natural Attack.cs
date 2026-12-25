using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An attack a creature's body gives it, such as a wolf's jaws: the name requirements read and the weapon its Strikes use.
    public sealed class NaturalAttack
    {
        public readonly string AttackName;
        public readonly string WeaponPath;
        // The traits the attack has over those of the weapon, which then takes the name of the attack. Null for one that is the weapon itself.
        private readonly List<string> ListAddedTraitPath;
        private Weapon AttackWeapon;

        public NaturalAttack(string AttackName, string WeaponPath)
        {
            this.AttackName = AttackName;
            this.WeaponPath = WeaponPath;
        }

        public NaturalAttack(string AttackName, string WeaponPath, List<string> ListAddedTraitPath)
        {
            this.AttackName = AttackName;
            this.WeaponPath = WeaponPath;
            this.ListAddedTraitPath = ListAddedTraitPath;
        }

        // The weapon stays the same, so what counts its Strikes knows it.
        public Weapon GetWeapon()
        {
            if (AttackWeapon == null)
            {
                AttackWeapon = new Weapon(WeaponPath, null);
                if (ListAddedTraitPath != null)
                {
                    AttackWeapon.Name = AttackName;
                    AttackWeapon.ListTraitsRelativePath.AddRange(ListAddedTraitPath);
                }
            }

            return AttackWeapon;
        }
    }
}
