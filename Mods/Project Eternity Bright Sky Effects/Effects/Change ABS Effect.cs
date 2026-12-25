using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The monster gives more or less ABS. Goes with the Monster Defeated requirement.
    /// </summary>
    public sealed class ChangeAbsEffect : DarkCloud2Effect
    {
        public const string Name = "Bright Sky Change ABS";
        private const float DefaultPercent = 100f;

        private float _Percent;

        public ChangeAbsEffect()
            : this(null)
        {
        }

        public ChangeAbsEffect(DarkCloud2EffectParams Params)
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
            Params.GlobalContext.Target.AbsRate *= _Percent / 100f;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            ChangeAbsEffect NewEffect = new ChangeAbsEffect(Params);
            NewEffect._Percent = _Percent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeAbsEffect CopiedEffect = (ChangeAbsEffect)Copy;
            _Percent = CopiedEffect._Percent;
        }

        #region Properties

        [Category("ABS"),
        Description("What the ABS becomes, in percent: 120 for a fifth more."),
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
