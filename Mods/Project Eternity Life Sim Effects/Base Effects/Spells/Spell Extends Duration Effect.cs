using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell goes on for one more round, up to a limit, as a streak that lasts while its creatures keep winning. Runs at any moment of the lasting spell.
    public sealed class SpellExtendsDurationEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Extends Duration";

        private string _When = "Always";
        private int _MaximumRounds = 2;

        public SpellExtendsDurationEffect()
            : base(Name, false)
        {
        }

        public SpellExtendsDurationEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _MaximumRounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_MaximumRounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ExtendsSpellWhen = _When;
            Params.SpellCastContext.Outcome.MaximumRoundsLeft = _MaximumRounds;
            return "Longer duration";
        }

        protected override BaseEffect DoCopy()
        {
            SpellExtendsDurationEffect NewEffect = new SpellExtendsDurationEffect(Params);
            NewEffect._When = _When;
            NewEffect._MaximumRounds = _MaximumRounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellExtendsDurationEffect CopyEffect = (SpellExtendsDurationEffect)Copy;
            _When = CopyEffect._When;
            _MaximumRounds = CopyEffect._MaximumRounds;
        }

        #region Properties

        [Category("Result")]
        [Description("The degrees at which it goes on, separated by |, as Failure for a failure or worse, FailureOnly, Hit or Always.")]
        [DefaultValue("Always")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Duration")]
        [Description("The most rounds it can have left, the one in progress included.")]
        [DefaultValue(2)]
        public int MaximumRounds
        {
            get
            {
                return _MaximumRounds;
            }
            set
            {
                _MaximumRounds = value;
            }
        }

        #endregion
    }
}
