using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the shield the character wears or holds has one of these names, as a buckler.
    public sealed class CharacterShieldNameRequirement : LifeSimRequirement
    {
        private string _ShieldNames = "Buckler";

        public CharacterShieldNameRequirement()
            : this(null)
        {
        }

        public CharacterShieldNameRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Shield Name", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ShieldNames = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ShieldNames);
        }

        public override bool CanActivatePassive()
        {
            Shield HeldShield = Params.BattleContext.Self.Combat.HeldShield;
            if (HeldShield == null)
            {
                return false;
            }

            foreach (string ShieldName in _ShieldNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.Equals(ShieldName, HeldShield.Name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterShieldNameRequirement NewRequirement = new CharacterShieldNameRequirement(Params);
            NewRequirement._ShieldNames = _ShieldNames;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterShieldNameRequirement CopyRequirement = (CharacterShieldNameRequirement)Copy;
            _ShieldNames = CopyRequirement._ShieldNames;
        }

        #region Properties

        [Category("Shield")]
        [Description("The names of the shields, separated by |.")]
        [DefaultValue("Buckler")]
        public string ShieldNames
        {
            get
            {
                return _ShieldNames;
            }

            set
            {
                _ShieldNames = value;
            }
        }

        #endregion
    }
}
