using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The monster leaves more or less money. Goes with the Monster Defeated requirement.
    /// </summary>
    public sealed class ChangeMoneyEffect : DarkCloud2Effect
    {
        public const string Name = "Bright Sky Change Money";
        private const float DefaultPercent = 0f;

        private float _Percent;

        public ChangeMoneyEffect()
            : this(null)
        {
        }

        public ChangeMoneyEffect(DarkCloud2EffectParams Params)
            : base(Name, Params)
        {
            _Percent = DefaultPercent;
        }

        protected override void Load(BinaryReader BR)
        {
            _Percent = BR.ReadSingle();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Percent);
        }

        protected override string DoExecuteEffect()
        {
            Params.GlobalContext.Target.AddedMoneyRate += _Percent / 100f;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            ChangeMoneyEffect NewEffect = new ChangeMoneyEffect(Params);
            NewEffect._Percent = _Percent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeMoneyEffect CopiedEffect = (ChangeMoneyEffect)Copy;
            _Percent = CopiedEffect._Percent;
        }

        #region Properties

        [Category("Money"),
        Description("The money added, in percent of what the monster has; under 0 for less."),
        DefaultValue(DefaultPercent)]
        public float Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        #endregion
    }
}
