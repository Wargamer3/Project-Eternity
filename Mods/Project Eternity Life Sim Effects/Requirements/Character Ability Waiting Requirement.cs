using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character still has to wait before it can use the ability again, the opposite of Life Sim Character Ability Ready.
    public sealed class CharacterAbilityWaitingRequirement : LifeSimRequirement
    {
        private string _CooldownKey = "";

        public CharacterAbilityWaitingRequirement()
            : this(null)
        {
        }

        public CharacterAbilityWaitingRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Ability Waiting", Params)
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
            return Params.BattleContext.Self.Combat.HasAbilityCooldown(_CooldownKey);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterAbilityWaitingRequirement NewRequirement = new CharacterAbilityWaitingRequirement(Params);
            NewRequirement._CooldownKey = _CooldownKey;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterAbilityWaitingRequirement CopyRequirement = (CharacterAbilityWaitingRequirement)Copy;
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
