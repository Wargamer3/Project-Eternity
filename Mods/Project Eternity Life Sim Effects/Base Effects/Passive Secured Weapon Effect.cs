using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon the character chose can't be taken from its hand nor dropped, as one built into its arm.
    public sealed class PassiveSecuredWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Secured Weapon";

        private string _ChoiceName = "";

        public PassiveSecuredWeaponEffect()
            : base(Name, false)
        {
        }

        public PassiveSecuredWeaponEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ChoiceName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter WeaponUser = Params.BattleContext.Self;
            string ChosenWeaponPath = WeaponUser.GetLevelUpSelection(_ChoiceName);
            if (!string.IsNullOrEmpty(ChosenWeaponPath))
            {
                WeaponUser.Combat.ListSecuredWeaponPath.Add(ChosenWeaponPath);
            }

            return "Holds it fast";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSecuredWeaponEffect NewEffect = new PassiveSecuredWeaponEffect(Params);
            NewEffect._ChoiceName = _ChoiceName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSecuredWeaponEffect CopyEffect = (PassiveSecuredWeaponEffect)Copy;
            _ChoiceName = CopyEffect._ChoiceName;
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
