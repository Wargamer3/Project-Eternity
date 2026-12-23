using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moment a creature casts a spell, valid when that spell has one of the traits, as polymorph.
    public sealed class TriggeringSpellTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public TriggeringSpellTraitRequirement()
            : this(null)
        {
        }

        public TriggeringSpellTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Triggering Spell Trait", Params)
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
            foreach (string ListedTraitPath in _TraitPaths.Split('|'))
            {
                if (Params.SpellCastContext.Trigger.Spell.HasTrait(ListedTraitPath.Trim()))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            TriggeringSpellTraitRequirement NewRequirement = new TriggeringSpellTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            TriggeringSpellTraitRequirement CopyRequirement = (TriggeringSpellTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Spell")]
        [Description("The paths of the traits, separated by |.")]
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
