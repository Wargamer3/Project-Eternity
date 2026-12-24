using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // On the degree of the save of the creature the moment acts on, the save the reactor was about to attempt gains a status bonus. Runs at the Before Save moment.
    public sealed class SpellRaisesTriggeringSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Raises Triggering Save";

        private string _When = "FailureOnly";
        private int _StatusBonus = 2;

        public SpellRaisesTriggeringSaveEffect()
            : base(Name, false)
        {
        }

        public SpellRaisesTriggeringSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _StatusBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_StatusBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            Outcome.RaisesSaveWhen = _When;
            Outcome.RaisedSaveBonus = _StatusBonus;
            Outcome.RaisingReaction = Params.SaveContext.UsedReaction;
            return "Save raised by " + _StatusBonus;
        }

        protected override BaseEffect DoCopy()
        {
            SpellRaisesTriggeringSaveEffect NewEffect = new SpellRaisesTriggeringSaveEffect(Params);
            NewEffect._When = _When;
            NewEffect._StatusBonus = _StatusBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRaisesTriggeringSaveEffect CopyEffect = (SpellRaisesTriggeringSaveEffect)Copy;
            _When = CopyEffect._When;
            _StatusBonus = CopyEffect._StatusBonus;
        }

        #region Properties

        [Category("Result")]
        [Description("The degrees at which the save is raised, separated by |, as Failure for a failure or worse, FailureOnly, Hit or Always.")]
        [DefaultValue("FailureOnly")]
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

        [Category("Result")]
        [Description("The status bonus to the save.")]
        [DefaultValue(2)]
        public int StatusBonus
        {
            get
            {
                return _StatusBonus;
            }
            set
            {
                _StatusBonus = value;
            }
        }

        #endregion
    }
}
