using System;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class CharacterCombatLoadout
    {
        public string WeaponPath { get; set; } = "";
        // A second weapon carried in the other hand, such as a second dagger or a backup reach weapon.
        public string OtherWeaponPath { get; set; } = "";
        public string ArmorPath { get; set; } = "";
        public string ShieldPath { get; set; } = "";


        public static CharacterCombatLoadout Read(BinaryReader BR)
        {
            if (!BR.ReadBoolean())
            {
                return null;
            }

            CharacterCombatLoadout Loadout = new CharacterCombatLoadout
            {
                WeaponPath = BR.ReadString(),
                OtherWeaponPath = BR.ReadString(),
                ArmorPath = BR.ReadString(),
                ShieldPath = BR.ReadString(),
            };

            Loadout.Validate();
            return Loadout;
        }

        public static void Write(BinaryWriter BW, CharacterCombatLoadout Loadout)
        {
            if (Loadout == null)
            {
                BW.Write(false);
                return;
            }

            Loadout.Validate();
            BW.Write(true);
            BW.Write(Loadout.WeaponPath);
            BW.Write(Loadout.OtherWeaponPath);
            BW.Write(Loadout.ArmorPath);
            BW.Write(Loadout.ShieldPath);
        }

        public void Validate()
        {
            if (WeaponPath == null || WeaponPath != WeaponPath.Trim() || Path.IsPathRooted(WeaponPath) || WeaponPath.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                throw new InvalidDataException("Starting weapon must be an empty or relative weapon path without an extension.");
            }
            foreach (string ActiveSegment in WeaponPath.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (ActiveSegment == "." || ActiveSegment == ".." || ActiveSegment.Contains(":"))
                {
                    throw new InvalidDataException("Starting weapon paths cannot traverse directories.");
                }
            }
        }

        public void Apply(PlayerCharacter Character)
        {
            Validate();
            if (!string.IsNullOrEmpty(WeaponPath))
            {
                Character.Combat.Equip(new Weapon(WeaponPath, null));
            }
            if (!string.IsNullOrEmpty(OtherWeaponPath))
            {
                Character.Combat.Hold(new Weapon(OtherWeaponPath, null));
            }
            if (!string.IsNullOrEmpty(ArmorPath))
            {
                Character.Combat.EquipArmor(new Armor(ArmorPath, null, null, null, null, null));
            }
            if (!string.IsNullOrEmpty(ShieldPath))
            {
                Character.Combat.EquipShield(new Shield(ShieldPath, null));
            }
        }
    }
}
