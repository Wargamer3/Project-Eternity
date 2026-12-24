using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user draws one of the weapons it carries, which the cast offers as its options, and the last Strike of the spell is made with it. A melee weapon that can be
    // thrown can be thrown at once. Runs at the Spell Cast moment, after the Strike.
    public sealed class SpellDrawsWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Draws Weapon";

        public SpellDrawsWeaponEffect()
            : base(Name, false)
        {
        }

        public SpellDrawsWeaponEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.ListStrike.Count == 0)
            {
                return "Has no Strike";
            }

            SpellStrikeRules LastStrikeRules = SpellCastContext.ListStrike[SpellCastContext.ListStrike.Count - 1];
            LastStrikeRules.DrawsWeapon = true;
            int FreeHands = WeaponGrip.CountUsableHands(Params.BattleContext.Self);
            foreach (Weapon CarriedWeapon in CarriedWeapons.GetPutAwayWeapons(Params.BattleContext.Self))
            {
                if (!CarriedWeapon.Load.IsReady() || !CarriedWeapons.CanDraw(Params.BattleContext.Self, CarriedWeapon, FreeHands))
                {
                    continue;
                }

                CarriedWeapon.EnsureTraits();
                OfferWeapon(LastStrikeRules, CarriedWeapon, false);
                if (CarriedWeapon.WeaponType == Weapon.WeaponTypes.Melee && CarriedWeapon.CanBeThrown())
                {
                    OfferWeapon(LastStrikeRules, CarriedWeapon, true);
                }
            }

            return "Draws a weapon";
        }

        // The first one offered is drawn when the cast has no option of its own yet.
        private void OfferWeapon(SpellStrikeRules DrawingStrikeRules, Weapon CarriedWeapon, bool IsThrown)
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            string WeaponChoice = CarriedWeapon.Name;
            if (IsThrown)
            {
                WeaponChoice += " (thrown)";
            }

            if (SpellCastContext.ListCastChoice.Contains(WeaponChoice))
            {
                return;
            }

            SpellCastContext.ListCastChoice.Add(WeaponChoice);
            if (SpellCastContext.Choice == WeaponChoice || (string.IsNullOrEmpty(SpellCastContext.Choice) && DrawingStrikeRules.DrawnWeapon == null))
            {
                DrawingStrikeRules.DrawnWeapon = CarriedWeapon;
                DrawingStrikeRules.HurlsWeapon = IsThrown;
                SpellCastContext.WeaponHandling.DrawnWeapon = CarriedWeapon;
            }
        }

        protected override BaseEffect DoCopy()
        {
            SpellDrawsWeaponEffect NewEffect = new SpellDrawsWeaponEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
