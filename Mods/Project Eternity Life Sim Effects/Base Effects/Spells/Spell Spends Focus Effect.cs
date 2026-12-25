using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An action costs its user Focus Points, as a spell pushed out in a breath. Runs at the Spell Cast moment. The Character Has Focus Point requirement tells whether it can
    // pay.
    public sealed class SpellSpendsFocusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Spends Focus";

        private int _Points = 1;

        public SpellSpendsFocusEffect()
            : base(Name, false)
        {
        }

        public SpellSpendsFocusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Points = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Points);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.UserFocusChange -= _Points;
            return "Spends focus";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSpendsFocusEffect NewEffect = new SpellSpendsFocusEffect(Params);
            NewEffect._Points = _Points;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellSpendsFocusEffect CopyEffect = (SpellSpendsFocusEffect)Copy;
            _Points = CopyEffect._Points;
        }

        #region Properties

        [Category("Focus")]
        [Description("How many it spends.")]
        [DefaultValue(1)]
        public int Points
        {
            get
            {
                return _Points;
            }

            set
            {
                _Points = value;
            }
        }

        #endregion
    }
}
