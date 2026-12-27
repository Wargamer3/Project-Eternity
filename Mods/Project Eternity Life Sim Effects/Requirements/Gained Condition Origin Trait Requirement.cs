using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when the spell that gives the condition has one of the traits, as Mental.
    public sealed class GainedConditionOriginTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public GainedConditionOriginTraitRequirement()
            : this(null)
        {
        }

        public GainedConditionOriginTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Gained Condition Origin Trait", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
        }

        public override bool CanActivatePassive()
        {
            ActiveCondition GainedCondition = Params.SpellCastContext.Trigger.GainedCondition;
            if (GainedCondition.OriginSpell == null)
            {
                return false;
            }

            foreach (string TraitPath in _TraitPaths.Split('|'))
            {
                if (SaveEffect.HasTraitName(GainedCondition.OriginSpell.CastSpell.ListTraitsRelativePath, TraitPath.Trim()))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            GainedConditionOriginTraitRequirement NewRequirement = new GainedConditionOriginTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            GainedConditionOriginTraitRequirement CopyRequirement = (GainedConditionOriginTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Condition")]
        [Description("The traits, separated by |, under Life Sim/Traits.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }

            set
            {
                _TraitPaths = value;
            }
        }

        #endregion
    }
}
