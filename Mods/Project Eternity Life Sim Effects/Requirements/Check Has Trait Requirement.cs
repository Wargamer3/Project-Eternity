using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the check that was just made is for an action whose checks have the trait (Passive Check Trait), as bravado.
    public sealed class CheckHasTraitRequirement : LifeSimRequirement
    {
        private string _TraitPath = "";

        public CheckHasTraitRequirement()
            : this(null)
        {
        }

        public CheckHasTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Check Has Trait", Params)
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
            CheckEvent MadeCheck = Params.SpellCastContext.Trigger.Check;
            return MadeCheck.Creature.Combat.CheckTraits.Has(MadeCheck.ActionName, _TraitPath);
        }

        public override BaseSkillRequirement Copy()
        {
            CheckHasTraitRequirement NewRequirement = new CheckHasTraitRequirement(Params);
            NewRequirement._TraitPath = _TraitPath;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CheckHasTraitRequirement CopyRequirement = (CheckHasTraitRequirement)Copy;
            _TraitPath = CopyRequirement._TraitPath;
        }

        #region Properties

        [Category("Check")]
        [Description("The path of the trait under Life Sim/Traits.")]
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
