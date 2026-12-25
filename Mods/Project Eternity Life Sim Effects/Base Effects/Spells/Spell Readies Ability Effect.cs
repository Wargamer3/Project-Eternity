using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the spell is cast, its user can use an ability again that it was waiting for. Runs at the Spell Cast and the Shapes Spell moments.
    public sealed class SpellReadiesAbilityEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Readies Ability";

        private string _CooldownKey = "";

        public SpellReadiesAbilityEffect()
            : base(Name, false)
        {
        }

        public SpellReadiesAbilityEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CooldownKey = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CooldownKey);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListReadiedAbility.Add(_CooldownKey);
            return "Readies " + _CooldownKey;
        }

        protected override BaseEffect DoCopy()
        {
            SpellReadiesAbilityEffect NewEffect = new SpellReadiesAbilityEffect(Params);
            NewEffect._CooldownKey = _CooldownKey;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellReadiesAbilityEffect CopyEffect = (SpellReadiesAbilityEffect)Copy;
            _CooldownKey = CopyEffect._CooldownKey;
        }

        #region Properties

        [Category("Cooldown")]
        [Description("Name of the ability, the same as in Life Sim Character Ability Ready.")]
        [DefaultValue("")]
        public string CooldownKey
        {
            get
            {
                return _CooldownKey;
            }

            set
            {
                _CooldownKey = value;
            }
        }

        #endregion
    }
}
