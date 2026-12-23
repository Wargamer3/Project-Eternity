using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On a result against the spell, the creature becomes temporarily immune to getting one of its conditions again from this spell, whoever casts it. What else the spell does
    // still affects it.
    public sealed class SpellConditionImmunityEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Condition Immunity";

        private string _When = "Failure";
        private string _ConditionName = "";
        private int _Rounds = 0;
        private double _Hours = 0d;

        public SpellConditionImmunityEffect()
            : base(Name, false)
        {
        }

        public SpellConditionImmunityEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _ConditionName = BR.ReadString();
            _Rounds = BR.ReadInt32();
            _Hours = BR.ReadDouble();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_ConditionName);
            BW.Write(_Rounds);
            BW.Write(_Hours);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.Outcome.ListConditionImmunity.Add(new SpellConditionImmunity(SpellCastContext.CastSpell, _When, _ConditionName, _Rounds, _Hours));
            return "Immunity to " + _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellConditionImmunityEffect NewEffect = new SpellConditionImmunityEffect(Params);

            NewEffect._When = _When;
            NewEffect._ConditionName = _ConditionName;
            NewEffect._Rounds = _Rounds;
            NewEffect._Hours = _Hours;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellConditionImmunityEffect CopyEffect = (SpellConditionImmunityEffect)Copy;

            _When = CopyEffect._When;
            _ConditionName = CopyEffect._ConditionName;
            _Rounds = CopyEffect._Rounds;
            _Hours = CopyEffect._Hours;
        }

        #region Properties

        [Category("Immunity")]
        [Description("The result that gives the immunity, as the condition it is about.")]
        [DefaultValue("Failure")]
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

        [Category("Immunity")]
        [Description("The condition, as Blinded.")]
        [DefaultValue("")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }
            set
            {
                _ConditionName = value;
            }
        }

        [Category("Immunity")]
        [Description("How many rounds the immunity lasts.")]
        [DefaultValue(0)]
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

        [Category("Immunity")]
        [Description("How many hours the immunity lasts, added to the rounds.")]
        [DefaultValue(0d)]
        public double Hours
        {
            get
            {
                return _Hours;
            }
            set
            {
                _Hours = value;
            }
        }

        #endregion
    }
}
