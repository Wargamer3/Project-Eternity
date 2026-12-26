using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check the user of the spell makes has a circumstance bonus, as a threat right after another foe fell. Runs at the Spell Cast moment, after the check is added.
    public sealed class SpellCheckBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Bonus";

        private int _Bonus = 2;

        public SpellCheckBonusEffect()
            : base(Name, false)
        {
        }

        public SpellCheckBonusEffect(LifeSimCharacterParams Params)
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
            SpellUserCheck UserCheck = Params.SpellCastContext.Outcome.UserCheck;
            UserCheck.CircumstanceBonus = Math.Max(UserCheck.CircumstanceBonus, _Bonus);
            return "+" + _Bonus + " to the check";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCheckBonusEffect NewEffect = new SpellCheckBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellCheckBonusEffect CopyEffect = (SpellCheckBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Check")]
        [Description("The circumstance bonus to the check.")]
        [DefaultValue(2)]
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
