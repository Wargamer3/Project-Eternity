using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the capability the character has just used has the trait.
    public sealed class UsedCapabilityHasTraitRequirement : LifeSimRequirement
    {
        private string _TraitPath = "";

        public UsedCapabilityHasTraitRequirement()
            : this(null)
        {
        }

        public UsedCapabilityHasTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Used Capability Has Trait", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPath = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.UsedCapability.HasTraitAsset(_TraitPath);
        }

        public override BaseSkillRequirement Copy()
        {
            UsedCapabilityHasTraitRequirement NewRequirement = new UsedCapabilityHasTraitRequirement(Params);

            NewRequirement._TraitPath = _TraitPath;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            UsedCapabilityHasTraitRequirement CopyRequirement = (UsedCapabilityHasTraitRequirement)Copy;

            _TraitPath = CopyRequirement._TraitPath;
        }

        #region Properties

        [Category("Capability")]
        [Description("Trait path relative to Life Sim/Traits, without the extension.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }
            set
            {
                _TraitPath = value;
            }
        }

        #endregion
    }
}
