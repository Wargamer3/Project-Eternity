using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How long the spell lasts on the degree of its target's save, as 1 round after a success and 10 minutes after a failure. At the other degrees it lasts as its own duration says.
    // For a spell with one target, added at the Spell Cast moment.
    public sealed class SpellDurationOnResultEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Duration On Result";

        private string _When = "Success";
        private int _Rounds = 1;

        public SpellDurationOnResultEffect()
            : base(Name, false)
        {
        }

        public SpellDurationOnResultEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _Rounds = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_Rounds);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListResultDuration.Add(new SpellResultDuration(_When, _Rounds));
            return "Duration of the result";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDurationOnResultEffect NewEffect = new SpellDurationOnResultEffect(Params);
            NewEffect._When = _When;
            NewEffect._Rounds = _Rounds;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDurationOnResultEffect CopyEffect = (SpellDurationOnResultEffect)Copy;
            _When = CopyEffect._When;
            _Rounds = CopyEffect._Rounds;
        }

        #region Properties

        [Category("Result")]
        [Description("The degrees at which it lasts that long, separated by |, as Success, FailureOnly or CriticalFailure.")]
        [DefaultValue("Success")]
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
        [Description("How many of its user's turns it lasts, as 10 for 1 minute.")]
        [DefaultValue(1)]
        public int Rounds
        {
            get
            {
                return _Rounds;
            }
            set
            {
                _Rounds = value;
            }
        }

        #endregion
    }
}
