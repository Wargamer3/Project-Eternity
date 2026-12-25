using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The wounded condition of the creature goes up, as that of one that comes back from the state that kept it alive. Runs at a moment of a lasting spell, as Spell Dismiss.
    public sealed class SpellRaisesWoundedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Raises Wounded";

        private int _Increase = 1;

        public SpellRaisesWoundedEffect()
            : base(Name, false)
        {
        }

        public SpellRaisesWoundedEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Increase = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Increase);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.AddedWounds += _Increase;
            return "Wounded raised by " + _Increase;
        }

        protected override BaseEffect DoCopy()
        {
            SpellRaisesWoundedEffect NewEffect = new SpellRaisesWoundedEffect(Params);
            NewEffect._Increase = _Increase;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRaisesWoundedEffect CopyEffect = (SpellRaisesWoundedEffect)Copy;
            _Increase = CopyEffect._Increase;
        }

        #region Properties

        [Category("Toll")]
        [Description("How much the wounded condition goes up.")]
        [DefaultValue(1)]
        public int Increase
        {
            get
            {
                return _Increase;
            }
            set
            {
                _Increase = value;
            }
        }

        #endregion
    }
}
