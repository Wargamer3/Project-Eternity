using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At a degree of its save, the attacker whose attack triggered the reaction spell rolls that attack twice and keeps the worse result. A fortune on the roll
    // cancels it. Added at the Spell Cast moment of a spell cast as the reaction to an attack.
    public sealed class SpellAttackMisfortuneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Attack Misfortune";

        private string _When = "Failure";

        public SpellAttackMisfortuneEffect()
            : base(Name, false)
        {
        }

        public SpellAttackMisfortuneEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.AttackMisfortuneWhen = _When;

            return "Attack misfortune";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAttackMisfortuneEffect NewEffect = new SpellAttackMisfortuneEffect(Params);

            NewEffect._When = _When;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAttackMisfortuneEffect CopyEffect = (SpellAttackMisfortuneEffect)Copy;

            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Misfortune")]
        [Description("Save degree that gives the misfortune: Critical, Success, FailureOnly, Failure (both failures) or CriticalFailure.")]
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

        #endregion
    }
}
