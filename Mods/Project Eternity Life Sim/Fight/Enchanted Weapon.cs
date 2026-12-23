namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon a spell is cast on, in the hands of the creature that held it then, or that creature's unarmed attacks.
    public sealed class EnchantedWeapon
    {
        public readonly PlayerCharacter Holder;
        // Null for the unarmed attacks of the creature.
        public readonly Weapon HeldWeapon;

        public EnchantedWeapon(PlayerCharacter Holder, Weapon HeldWeapon)
        {
            this.Holder = Holder;
            this.HeldWeapon = HeldWeapon;
        }

        public bool IsUsedBy(Weapon Attack)
        {
            if (HeldWeapon == null)
            {
                return Attack.WeaponCategory == Weapon.WeaponCategories.Unarmed;
            }

            return HeldWeapon.IsSameObjectAs(Attack);
        }

        public bool IsSameWeapon(EnchantedWeapon OtherWeapon)
        {
            if (HeldWeapon == null)
            {
                return OtherWeapon.HeldWeapon == null && Holder == OtherWeapon.Holder;
            }

            return HeldWeapon.IsSameObjectAs(OtherWeapon.HeldWeapon);
        }

        public string GetName()
        {
            string WeaponName = "Unarmed attacks";
            if (HeldWeapon != null)
            {
                WeaponName = HeldWeapon.Name;
            }

            return Holder.Name + ": " + WeaponName;
        }
    }
}
