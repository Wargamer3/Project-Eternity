using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures have a circumstance bonus to their saves against the spell in a fight, as those whose user or its allies threaten them and that it tries to charm. Runs
    // at the Spell Cast moment.
    public sealed class SpellEasesSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Eases Save";

        private int _Bonus = 4;

        public SpellEasesSaveEffect()
            : base(Name, false)
        {
        }

        public SpellEasesSaveEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.SaveCircumstanceBonus = _Bonus;
            return "+" + _Bonus + " to saves against it";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEasesSaveEffect NewEffect = new SpellEasesSaveEffect(Params);
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEasesSaveEffect CopyEffect = (SpellEasesSaveEffect)Copy;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Save")]
        [Description("The bonus.")]
        [DefaultValue(4)]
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
