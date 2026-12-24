using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell can be aimed as far as the ranged weapon of the last Strike it has its user make shoots. Runs at the Spell Cast moment, after the Strike.
    public sealed class SpellWeaponRangeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Weapon Range";

        public SpellWeaponRangeEffect()
            : base(Name, false)
        {
        }

        public SpellWeaponRangeEffect(LifeSimCharacterParams Params)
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

            PlayerCharacter Striker = Params.BattleContext.Self;
            Weapon StrikeAttack = SpellCastContext.ListStrike[SpellCastContext.ListStrike.Count - 1].GetAttack(Striker, SpellCastContext.LastingSpell);
            if (StrikeAttack != null)
            {
                float RangeUnits = PracticeMath.MaximumRangeUnits(StrikeAttack.GetRangeIncrementFeet(), Striker.Combat.FarShot);
                SpellCastContext.RangeFeet = Convert.ToInt32(RangeUnits / PracticeMath.ToUnits(1f));
            }

            return "Range of the weapon";
        }

        protected override BaseEffect DoCopy()
        {
            SpellWeaponRangeEffect NewEffect = new SpellWeaponRangeEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
