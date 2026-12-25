using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The weapon wears faster or slower. Goes with the Wear requirement.
    /// </summary>
    public sealed class ChangeWearEffect : DarkCloud2Effect
    {
        public const string Name = "Bright Sky Change Wear";
        private const float DefaultPercent = 100f;

        private float _Percent;

        public ChangeWearEffect()
            : this(null)
        {
        }

        public ChangeWearEffect(DarkCloud2EffectParams Params)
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
            Params.GlobalContext.Wear *= _Percent / 100f;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            ChangeWearEffect NewEffect = new ChangeWearEffect(Params);
            NewEffect._Percent = _Percent;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeWearEffect CopiedEffect = (ChangeWearEffect)Copy;
            _Percent = CopiedEffect._Percent;
        }

        #region Properties

        [Category("Wear"),
        Description("What the wear becomes, in percent: 80 for a weapon that lasts longer."),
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
