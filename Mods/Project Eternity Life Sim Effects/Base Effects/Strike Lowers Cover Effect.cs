using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The cover of the target counts some degrees lower against the Strike: from greater to standard, to lesser, to none. Runs at the Before Strike Roll moment.
    public sealed class StrikeLowersCoverEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Lowers Cover";

        private int _Degrees = 1;

        public StrikeLowersCoverEffect()
            : base(Name, false)
        {
        }

        public StrikeLowersCoverEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Degrees = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Degrees);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Roll.CoverDegreesRemoved += _Degrees;
            return "Lowers cover";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeLowersCoverEffect NewEffect = new StrikeLowersCoverEffect(Params);
            NewEffect._Degrees = _Degrees;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeLowersCoverEffect CopyEffect = (StrikeLowersCoverEffect)Copy;
            _Degrees = CopyEffect._Degrees;
        }

        #region Properties

        [Category("Strike")]
        [Description("How many degrees lower the cover of the target counts.")]
        [DefaultValue(1)]
        public int Degrees
        {
            get
            {
                return _Degrees;
            }
            set
            {
                _Degrees = value;
            }
        }

        #endregion
    }
}
