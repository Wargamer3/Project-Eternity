using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The flat check a condition asks to cast a spell has a lower DC for the creatures the spell affects, as a hum that helps a stupefied mind focus. Added at the Spell
    // Cast moment.
    public sealed class SpellEasesCastCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Eases Cast Check";

        private string _ConditionName = "Stupefied";
        private int _Reduction = 2;

        public SpellEasesCastCheckEffect()
            : base(Name, false)
        {
        }

        public SpellEasesCastCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
            _Reduction = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
            BW.Write(_Reduction);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.EasedCastCondition = _ConditionName;
            LastingSpell.CastCheckReduction = _Reduction;
            return "DC " + _Reduction + " lower while " + _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellEasesCastCheckEffect NewEffect = new SpellEasesCastCheckEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Reduction = _Reduction;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellEasesCastCheckEffect CopyEffect = (SpellEasesCastCheckEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
            _Reduction = CopyEffect._Reduction;
        }

        #region Properties

        [Category("Condition")]
        [Description("The condition that asks for the flat check.")]
        [DefaultValue("Stupefied")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }

            set
            {
                _ConditionName = value;
            }
        }

        [Category("Condition")]
        [Description("How much lower the DC is.")]
        [DefaultValue(2)]
        public int Reduction
        {
            get
            {
                return _Reduction;
            }

            set
            {
                _Reduction = value;
            }
        }

        #endregion
    }
}
