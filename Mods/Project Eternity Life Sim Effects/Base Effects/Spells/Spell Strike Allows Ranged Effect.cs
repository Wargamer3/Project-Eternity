using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last Strike of the spell can also be made with a ranged weapon or a thrown one, within some range increments. Runs right after Life Sim Spell Strike.
    public sealed class SpellStrikeAllowsRangedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Allows Ranged";

        private string _RangedWeaponGroup = "";
        private int _RangeIncrements = 1;

        public SpellStrikeAllowsRangedEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeAllowsRangedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangedWeaponGroup = BR.ReadString();
            _RangeIncrements = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangedWeaponGroup);
            BW.Write(_RangeIncrements);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<SpellStrikeRules> ListStrike = Params.SpellCastContext.ListStrike;
            if (ListStrike.Count > 0)
            {
                SpellStrikeRules LastStrikeRules = ListStrike[ListStrike.Count - 1];
                LastStrikeRules.Attack = SpellStrikeRules.Attacks.Any;
                LastStrikeRules.RangedWeaponGroup = _RangedWeaponGroup;
                LastStrikeRules.RangeIncrements = _RangeIncrements;
            }

            return "Ranged Strike allowed";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeAllowsRangedEffect NewEffect = new SpellStrikeAllowsRangedEffect(Params);
            NewEffect._RangedWeaponGroup = _RangedWeaponGroup;
            NewEffect._RangeIncrements = _RangeIncrements;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeAllowsRangedEffect CopyEffect = (SpellStrikeAllowsRangedEffect)Copy;
            _RangedWeaponGroup = CopyEffect._RangedWeaponGroup;
            _RangeIncrements = CopyEffect._RangeIncrements;
        }

        #region Properties

        [Category("Strike")]
        [Description("The only group the ranged weapon can be from, such as Firearm. Empty for any.")]
        [DefaultValue("")]
        public string RangedWeaponGroup
        {
            get
            {
                return _RangedWeaponGroup;
            }

            set
            {
                _RangedWeaponGroup = value;
            }
        }

        [Category("Strike")]
        [Description("How many range increments away the target can be.")]
        [DefaultValue(1)]
        public int RangeIncrements
        {
            get
            {
                return _RangeIncrements;
            }

            set
            {
                _RangeIncrements = value;
            }
        }

        #endregion
    }
}
