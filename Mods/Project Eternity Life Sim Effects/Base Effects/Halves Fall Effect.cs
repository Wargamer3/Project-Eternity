using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character that lands from a fall takes half of its damage. Goes with Life Sim Lands From A Fall.
    public sealed class HalvesFallEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Halves Fall";

        private bool _LandsOnFeet = false;

        public HalvesFallEffect()
            : base(Name, false)
        {
        }

        public HalvesFallEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _LandsOnFeet = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_LandsOnFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            FallLanding TriggeringLanding = Params.SpellCastContext.Trigger.Landing;
            TriggeringLanding.IsHalved = true;
            TriggeringLanding.LandsOnFeet = TriggeringLanding.LandsOnFeet || _LandsOnFeet;
            return "Half a fall";
        }

        protected override BaseEffect DoCopy()
        {
            HalvesFallEffect NewEffect = new HalvesFallEffect(Params);
            NewEffect._LandsOnFeet = _LandsOnFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            HalvesFallEffect CopyEffect = (HalvesFallEffect)Copy;
            _LandsOnFeet = CopyEffect._LandsOnFeet;
        }

        #region Properties

        [Category("Fall")]
        [Description("The character isn't prone after the fall.")]
        [DefaultValue(false)]
        public bool LandsOnFeet
        {
            get
            {
                return _LandsOnFeet;
            }

            set
            {
                _LandsOnFeet = value;
            }
        }

        #endregion
    }
}
