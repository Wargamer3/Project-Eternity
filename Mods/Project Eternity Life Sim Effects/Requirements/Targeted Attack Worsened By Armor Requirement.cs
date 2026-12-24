using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Targeted Attack Would Hit moment, valid when a circumstance bonus to the Armor Class of the target would make the degree of the attack worse.
    public sealed class TargetedAttackWorsenedByArmorRequirement : LifeSimRequirement
    {
        private int _CircumstanceArmor = 2;

        public TargetedAttackWorsenedByArmorRequirement()
            : this(null)
        {
        }

        public TargetedAttackWorsenedByArmorRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Targeted Attack Worsened By Armor", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CircumstanceArmor = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_CircumstanceArmor);
        }

        public override bool CanActivatePassive()
        {
            int ArmorThatHelps = Params.TargetedAttackContext.ArmorThatHelps;
            return ArmorThatHelps > 0 && ArmorThatHelps <= _CircumstanceArmor;
        }

        public override BaseSkillRequirement Copy()
        {
            TargetedAttackWorsenedByArmorRequirement NewRequirement = new TargetedAttackWorsenedByArmorRequirement(Params);
            NewRequirement._CircumstanceArmor = _CircumstanceArmor;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TargetedAttackWorsenedByArmorRequirement CopyRequirement = (TargetedAttackWorsenedByArmorRequirement)Copy;
            _CircumstanceArmor = CopyRequirement._CircumstanceArmor;
        }

        #region Properties

        [Category("Attack")]
        [Description("The circumstance bonus the reaction gives the target of the attack.")]
        [DefaultValue(2)]
        public int CircumstanceArmor
        {
            get
            {
                return _CircumstanceArmor;
            }
            set
            {
                _CircumstanceArmor = value;
            }
        }

        #endregion
    }
}
