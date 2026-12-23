using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character can use the ability again, as one it can use once per hour. The Life Sim Ability Cooldown effect starts the wait.
    public sealed class CharacterAbilityReadyRequirement : LifeSimRequirement
    {
        private string _CooldownKey = "";

        public CharacterAbilityReadyRequirement()
            : this(null)
        {
        }

        public CharacterAbilityReadyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Ability Ready", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CooldownKey = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_CooldownKey);
        }

        public override bool CanActivatePassive()
        {
            return !Params.BattleContext.Self.Combat.HasAbilityCooldown(_CooldownKey);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterAbilityReadyRequirement NewRequirement = new CharacterAbilityReadyRequirement(Params);

            NewRequirement._CooldownKey = _CooldownKey;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterAbilityReadyRequirement CopyRequirement = (CharacterAbilityReadyRequirement)Copy;

            _CooldownKey = CopyRequirement._CooldownKey;
        }

        #region Properties

        [Category("Cooldown")]
        [Description("The key of the ability, the same as in the effect that starts its cooldown.")]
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
