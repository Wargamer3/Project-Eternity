using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Sets the range of a spell whose range depends on how it is cast, such as the actions spent on heal. Added at the Spell Cast moment.
    public sealed class SpellRangeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Range";

        private int _RangeFeet = 30;

        public SpellRangeEffect()
            : base(Name, false)
        {
        }

        public SpellRangeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RangeFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RangeFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.RangeFeet = _RangeFeet;
            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            SpellRangeEffect NewEffect = new SpellRangeEffect(Params);
            NewEffect._RangeFeet = _RangeFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRangeEffect CopyEffect = (SpellRangeEffect)Copy;
            _RangeFeet = CopyEffect._RangeFeet;
        }

        #region Properties

        [Category("Range")]
        [Description("Range of the spell, in feet.")]
        [DefaultValue(30)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }
            set
            {
                _RangeFeet = value;
            }
        }

        #endregion
    }
}
