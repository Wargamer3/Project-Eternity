using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The treatment leaves another action on its patient, for the duration of that one, on the degree of the check of the action. The other action takes the degree as its option, as
    // CriticalSuccess, when it offers one of that name.
    public sealed class SpellLeavesActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Leaves Action";

        private string _When = "Always";
        private string _ActionPath = "";

        public SpellLeavesActionEffect()
            : base(Name, false)
        {
        }

        public SpellLeavesActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _ActionPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_ActionPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.Treatment.ListLastingAction.Add(new TreatmentLastingAction(_When, _ActionPath));
            return "Leaves " + _ActionPath;
        }

        protected override BaseEffect DoCopy()
        {
            SpellLeavesActionEffect NewEffect = new SpellLeavesActionEffect(Params);
            NewEffect._When = _When;
            NewEffect._ActionPath = _ActionPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLeavesActionEffect CopyEffect = (SpellLeavesActionEffect)Copy;
            _When = CopyEffect._When;
            _ActionPath = CopyEffect._ActionPath;
        }

        #region Properties

        [Category("Treatment")]
        [Description("The degrees of the check that leave it: Always, Hit for any success, Success for one that isn't critical, Critical, Failure for any, FailureOnly, CriticalFailure, or several separated by |.")]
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

        [Category("Treatment")]
        [Description("Path of the other action under Life Sim/Spells, without the extension.")]
        [DefaultValue("")]
        public string ActionPath
        {
            get
            {
                return _ActionPath;
            }

            set
            {
                _ActionPath = value;
            }
        }

        #endregion
    }
}
