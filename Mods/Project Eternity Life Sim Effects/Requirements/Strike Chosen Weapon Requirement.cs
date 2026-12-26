using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike is with the base weapon the character chose, whatever its magic.
    public sealed class StrikeChosenWeaponRequirement : LifeSimRequirement
    {
        private string _ChoiceName = "";

        public StrikeChosenWeaponRequirement()
            : this(null)
        {
        }

        public StrikeChosenWeaponRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Chosen Weapon", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ChoiceName = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
        }

        public override bool CanActivatePassive()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            string ChosenWeaponPath = BattleContext.Self.GetLevelUpSelection(_ChoiceName);
            return !string.IsNullOrEmpty(ChosenWeaponPath) && BattleContext.Roll.Weapon != null && BattleContext.Roll.Weapon.GetBaseWeaponPath() == ChosenWeaponPath;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeChosenWeaponRequirement NewRequirement = new StrikeChosenWeaponRequirement(Params);
            NewRequirement._ChoiceName = _ChoiceName;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeChosenWeaponRequirement CopyRequirement = (StrikeChosenWeaponRequirement)Copy;
            _ChoiceName = CopyRequirement._ChoiceName;
        }

        #region Properties

        [Category("Weapon")]
        [Description("The name of the choice of the base weapon.")]
        [DefaultValue("")]
        public string ChoiceName
        {
            get
            {
                return _ChoiceName;
            }

            set
            {
                _ChoiceName = value;
            }
        }

        #endregion
    }
}
