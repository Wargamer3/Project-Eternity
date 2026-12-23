using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The weapons a character carries (chara_weapons[character][0..9]): ten cells, the equipped weapon among them. A large treasure box is
    /// refused while its weapon's owner has no free cell (CheckWeaponRot), and a new weapon takes the first free one (GetItem).
    /// </summary>
    public class WeaponStock
    {
        public const int Capacity = 10;

        public readonly OwnedWeapon[] ArrayWeapon;

        public WeaponStock()
        {
            ArrayWeapon = new OwnedWeapon[Capacity];
        }

        public int Count
        {
            get
            {
                int WeaponCount = 0;
                foreach (OwnedWeapon ActiveWeapon in ArrayWeapon)
                {
                    if (ActiveWeapon != null)
                    {
                        ++WeaponCount;
                    }
                }

                return WeaponCount;
            }
        }

        public bool IsFull
        {
            get
            {
                return Count >= Capacity;
            }
        }

        /// <summary>
        /// Puts the weapon in the first free cell. False when every cell is taken.
        /// </summary>
        public bool Add(OwnedWeapon NewWeapon)
        {
            for (int W = 0; W < ArrayWeapon.Length; ++W)
            {
                if (ArrayWeapon[W] == null)
                {
                    ArrayWeapon[W] = NewWeapon;
                    return true;
                }
            }

            return false;
        }

        public void Remove(OwnedWeapon LostWeapon)
        {
            for (int W = 0; W < ArrayWeapon.Length; ++W)
            {
                if (ArrayWeapon[W] == LostWeapon)
                {
                    ArrayWeapon[W] = null;
                    return;
                }
            }
        }

        /// <summary>
        /// EquipDefaultWeapon: the weapon a character without one takes, their first weapon, else a broken one, else any. A stock left empty gets
        /// a new copy of the first weapon.
        /// </summary>
        public OwnedWeapon GetDefaultWeapon(Weapon StartingWeapon)
        {
            OwnedWeapon BrokenWeapon = null;
            OwnedWeapon AnyWeapon = null;
            foreach (OwnedWeapon ActiveWeapon in ArrayWeapon)
            {
                if (ActiveWeapon == null)
                {
                    continue;
                }

                if (!ActiveWeapon.IsBroken && ActiveWeapon.Definition.RelativePath == StartingWeapon.RelativePath)
                {
                    return ActiveWeapon;
                }

                if (ActiveWeapon.IsBroken && BrokenWeapon == null)
                {
                    BrokenWeapon = ActiveWeapon;
                }

                AnyWeapon = ActiveWeapon;
            }

            if (BrokenWeapon != null)
            {
                return BrokenWeapon;
            }

            if (AnyWeapon == null)
            {
                AnyWeapon = new OwnedWeapon(StartingWeapon, false);
                Add(AnyWeapon);
            }

            return AnyWeapon;
        }

        /// <summary>
        /// A weapon that changed into another (broken, or repaired with Repair Powder) keeps its cell.
        /// </summary>
        public void Replace(OwnedWeapon OldWeapon, OwnedWeapon NewWeapon)
        {
            for (int W = 0; W < ArrayWeapon.Length; ++W)
            {
                if (ArrayWeapon[W] == OldWeapon)
                {
                    ArrayWeapon[W] = NewWeapon;
                    return;
                }
            }

            Add(NewWeapon);
        }

        /// <summary>
        /// Adds how many of each weapon the stock holds, by weapon path, as PresetSmallItemNo_Get counts them to lower their refusal chance.
        /// </summary>
        public void CountWeapons(Dictionary<string, int> DicWeaponCountByPath)
        {
            foreach (OwnedWeapon ActiveWeapon in ArrayWeapon)
            {
                if (ActiveWeapon == null)
                {
                    continue;
                }

                int HeldCount;
                DicWeaponCountByPath.TryGetValue(ActiveWeapon.Definition.RelativePath, out HeldCount);
                DicWeaponCountByPath[ActiveWeapon.Definition.RelativePath] = HeldCount + 1;
            }
        }
    }
}
