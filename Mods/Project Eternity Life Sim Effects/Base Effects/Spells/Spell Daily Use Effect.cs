using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell counts as one of the uses its user has of something each day, which Life Sim Character Daily Uses Left checks. Runs at the Spell Cast moment.
    public sealed class SpellDailyUseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Daily Use";

        private string _UseName = "";

        public SpellDailyUseEffect()
            : base(Name, false)
        {
        }

        public SpellDailyUseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _UseName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_UseName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.DailyUseName = _UseName;
            return "One use of " + _UseName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellDailyUseEffect NewEffect = new SpellDailyUseEffect(Params);
            NewEffect._UseName = _UseName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDailyUseEffect CopyEffect = (SpellDailyUseEffect)Copy;
            _UseName = CopyEffect._UseName;
        }

        #region Properties

        [Category("Use")]
        [Description("What is used, the same as in the requirement that counts what is left.")]
        [DefaultValue("")]
        public string UseName
        {
            get
            {
                return _UseName;
            }
            set
            {
                _UseName = value;
            }
        }

        #endregion
    }
}
