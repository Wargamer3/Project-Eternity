using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An item bonus to the check of the action. The best one counts, those of its user included.
    public sealed class SpellCheckItemBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Item Bonus";

        private int _Bonus = 1;

        public SpellCheckItemBonusEffect()
            : base(Name, false)
        {
        }

        public SpellCheckItemBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.UserCheck.ItemBonus = Math.Max(Params.SpellCastContext.Outcome.UserCheck.ItemBonus, _Bonus);
            return "+" + _Bonus + " to the check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCheckItemBonusEffect NewEffect = new SpellCheckItemBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCheckItemBonusEffect CopyEffect = (SpellCheckItemBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Check")]
        [Description("The item bonus to the check.")]
        [DefaultValue(1)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
