using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell has its user put away what it holds and draw other weapons it carries, chosen together. A shield stays on its arm. Runs at the Spell Cast moment.
    public sealed class SpellSwapsWeaponsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Swaps Weapons";

        private int _WeaponCount = 2;

        public SpellSwapsWeaponsEffect()
            : base(Name, false)
        {
        }

        public SpellSwapsWeaponsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _WeaponCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_WeaponCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter SpellUser = Params.BattleContext.Self;
            Params.SpellCastContext.WeaponHandling.SwapsWeapons = true;
            int UsableHands = WeaponGrip.CountUsableHands(SpellUser);
            foreach (Weapon HeldWeapon in SpellUser.Combat.GetHeldWeapons())
            {
                if (!WeaponGrip.IsWorn(HeldWeapon))
                {
                    UsableHands += HeldWeapon.GetRequiredHandCount();
                }
            }

            List<Weapon> ListCarriedWeapon = CarriedWeapons.GetPutAwayWeapons(SpellUser);
            foreach (Weapon CarriedWeapon in ListCarriedWeapon)
            {
                List<Weapon> ListSingleWeapon = new List<Weapon>();
                ListSingleWeapon.Add(CarriedWeapon);
                OfferWeapons(ListSingleWeapon, UsableHands);
            }

            for (int F = 0; F < ListCarriedWeapon.Count && _WeaponCount > 1; F++)
            {
                for (int S = F + 1; S < ListCarriedWeapon.Count; S++)
                {
                    List<Weapon> ListWeaponPair = new List<Weapon>();
                    ListWeaponPair.Add(ListCarriedWeapon[F]);
                    ListWeaponPair.Add(ListCarriedWeapon[S]);
                    OfferWeapons(ListWeaponPair, UsableHands);
                }
            }

            return "Swaps weapons";
        }

        // Weapons the hands of the spell user can hold together are a choice of the cast. Without a choice, it draws the first ones.
        private void OfferWeapons(List<Weapon> ListOfferedWeapon, int UsableHands)
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int NeededHands = 0;
            string WeaponChoice = string.Empty;
            foreach (Weapon OfferedWeapon in ListOfferedWeapon)
            {
                if (WeaponGrip.IsWorn(OfferedWeapon))
                {
                    return;
                }

                NeededHands += OfferedWeapon.GetRequiredHandCount();
                if (WeaponChoice.Length > 0)
                {
                    WeaponChoice += " and ";
                }

                WeaponChoice += OfferedWeapon.Name;
            }

            if (NeededHands > UsableHands || SpellCastContext.ListCastChoice.Contains(WeaponChoice))
            {
                return;
            }

            SpellCastContext.ListCastChoice.Add(WeaponChoice);
            List<Weapon> ListSwappedWeapon = SpellCastContext.WeaponHandling.ListSwappedWeapon;
            if (SpellCastContext.Choice == WeaponChoice || (string.IsNullOrEmpty(SpellCastContext.Choice) && ListSwappedWeapon.Count == 0))
            {
                ListSwappedWeapon.AddRange(ListOfferedWeapon);
            }
        }

        protected override BaseEffect DoCopy()
        {
            SpellSwapsWeaponsEffect NewEffect = new SpellSwapsWeaponsEffect(Params);
            NewEffect._WeaponCount = _WeaponCount;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSwapsWeaponsEffect CopyEffect = (SpellSwapsWeaponsEffect)Copy;
            _WeaponCount = CopyEffect._WeaponCount;
        }

        #region Properties

        [Category("Weapons")]
        [Description("How many weapons its user draws at most.")]
        [DefaultValue(2)]
        public int WeaponCount
        {
            get
            {
                return _WeaponCount;
            }
            set
            {
                _WeaponCount = value;
            }
        }

        #endregion
    }
}
