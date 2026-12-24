using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the After Shove Push moment, valid when the critical specialization of a weapon of the character knocks the creature back, instead of a Shove.
    public sealed class ShovePushByWeaponRequirement : LifeSimRequirement
    {
        private bool _Excluded = false;

        public ShovePushByWeaponRequirement()
            : this(null)
        {
        }

        public ShovePushByWeaponRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shove Push By Weapon", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return Params.ShovePushContext.IsStrikePush != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            ShovePushByWeaponRequirement NewRequirement = new ShovePushByWeaponRequirement(Params);
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShovePushByWeaponRequirement CopyRequirement = (ShovePushByWeaponRequirement)Copy;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Push")]
        [Description("Valid when a Shove pushes the creature instead.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
