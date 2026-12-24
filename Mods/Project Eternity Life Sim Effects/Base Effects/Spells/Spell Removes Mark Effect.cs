using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Takes a mark of the spell from a creature on the degree of a result, as once it did what the mark waited for (Spell Marks Creature).
    public sealed class SpellRemovesMarkEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Removes Mark";

        private string _MarkName = "Marked";
        private string _When = "Always";
        private bool _GoesToSpellUser = false;

        public SpellRemovesMarkEffect()
            : base(Name, false)
        {
        }

        public SpellRemovesMarkEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MarkName = BR.ReadString();
            _When = BR.ReadString();
            _GoesToSpellUser = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MarkName);
            BW.Write(_When);
            BW.Write(_GoesToSpellUser);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.TimedOutcome.ListMark.Add(new SpellCreatureMark(_When, _GoesToSpellUser, SpellClock.ClockEnds.SpellEnd, 1, _MarkName, true, false, null));
            return "Mark removed";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRemovesMarkEffect NewEffect = new SpellRemovesMarkEffect(Params);
            NewEffect._MarkName = _MarkName;
            NewEffect._When = _When;
            NewEffect._GoesToSpellUser = _GoesToSpellUser;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRemovesMarkEffect CopyEffect = (SpellRemovesMarkEffect)Copy;
            _MarkName = CopyEffect._MarkName;
            _When = CopyEffect._When;
            _GoesToSpellUser = CopyEffect._GoesToSpellUser;
        }

        #region Properties

        [Category("Mark")]
        [Description("The name of the mark.")]
        [DefaultValue("Marked")]
        public string MarkName
        {
            get
            {
                return _MarkName;
            }
            set
            {
                _MarkName = value;
            }
        }

        [Category("Result")]
        [Description("The degrees at which the mark is taken, separated by |, as Failure for a failure or worse, FailureOnly, Hit or Always.")]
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

        [Category("Creature")]
        [Description("It is taken from the spell user instead of the creature the moment acts on.")]
        [DefaultValue(false)]
        public bool GoesToSpellUser
        {
            get
            {
                return _GoesToSpellUser;
            }
            set
            {
                _GoesToSpellUser = value;
            }
        }

        #endregion
    }
}
