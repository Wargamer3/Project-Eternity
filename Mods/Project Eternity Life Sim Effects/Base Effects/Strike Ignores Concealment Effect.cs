using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike ignores the concealment of its target. Runs at the Before Strike Roll moment.
    public sealed class StrikeIgnoresConcealmentEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Ignores Concealment";

        private bool _SeesInvisibleAsConcealed = false;

        public StrikeIgnoresConcealmentEffect()
            : base(Name, false)
        {
        }

        public StrikeIgnoresConcealmentEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _SeesInvisibleAsConcealed = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_SeesInvisibleAsConcealed);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Roll.IgnoresConcealment = true;
            Params.BattleContext.Roll.SeesInvisibleAsConcealed |= _SeesInvisibleAsConcealed;
            return "Ignores concealment";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeIgnoresConcealmentEffect NewEffect = new StrikeIgnoresConcealmentEffect(Params);
            NewEffect._SeesInvisibleAsConcealed = _SeesInvisibleAsConcealed;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeIgnoresConcealmentEffect CopyEffect = (StrikeIgnoresConcealmentEffect)Copy;
            _SeesInvisibleAsConcealed = CopyEffect._SeesInvisibleAsConcealed;
        }

        #region Properties

        [Category("Strike")]
        [Description("True when an invisible target is concealed for the Strike instead of hidden.")]
        [DefaultValue(false)]
        public bool SeesInvisibleAsConcealed
        {
            get
            {
                return _SeesInvisibleAsConcealed;
            }
            set
            {
                _SeesInvisibleAsConcealed = value;
            }
        }

        #endregion
    }
}
