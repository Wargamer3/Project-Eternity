using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can use an ability again that it was waiting for.
    public sealed class AbilityReadiedEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Ability Readied";

        private string _CooldownKey = "";

        public AbilityReadiedEffect()
            : base(Name, false)
        {
        }

        public AbilityReadiedEffect(LifeSimCharacterParams Params)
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
            Params.BattleContext.Self.Combat.EndAbilityCooldown(_CooldownKey);
            return "Readies " + _CooldownKey;
        }

        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            AbilityReadiedEffect NewEffect = new AbilityReadiedEffect(Params);
            NewEffect._CooldownKey = _CooldownKey;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            AbilityReadiedEffect CopyEffect = (AbilityReadiedEffect)Copy;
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
