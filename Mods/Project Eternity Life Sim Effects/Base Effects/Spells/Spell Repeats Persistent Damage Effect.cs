using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The patient takes its persistent damage of some types once more on the degree of the check of the action, as a wound that a clumsy bandage opens.
    public sealed class SpellRepeatsPersistentDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Repeats Persistent Damage";

        private string _When = "CriticalFailure";
        private string _DamageTypes = "Bleed";

        public SpellRepeatsPersistentDamageEffect()
            : base(Name, false)
        {
        }

        public SpellRepeatsPersistentDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _DamageTypes = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_DamageTypes);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.Treatment.PersistentHarmWhen = _When;
            Params.SpellCastContext.Outcome.Treatment.PersistentHarmTypes = _DamageTypes;
            return "Can hurt again";
        }

        protected override BaseEffect DoCopy()
        {
            SpellRepeatsPersistentDamageEffect NewEffect = new SpellRepeatsPersistentDamageEffect(Params);
            NewEffect._When = _When;
            NewEffect._DamageTypes = _DamageTypes;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRepeatsPersistentDamageEffect CopyEffect = (SpellRepeatsPersistentDamageEffect)Copy;
            _When = CopyEffect._When;
            _DamageTypes = CopyEffect._DamageTypes;
        }

        #region Properties

        [Category("Treatment")]
        [Description("The degrees of the check that deal it: Always, Hit for any success, Success for one that isn't critical, Critical, Failure for any, FailureOnly, CriticalFailure, or several separated by |.")]
        [DefaultValue("CriticalFailure")]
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
        [Description("The types of the persistent damage, separated by |, or All.")]
        [DefaultValue("Bleed")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }

            set
            {
                _DamageTypes = value;
            }
        }

        #endregion
    }
}
