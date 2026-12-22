using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell User Casts Spell moment, valid when the spell its user casts has one of the traits, as a cold or a fire effect.
    public sealed class CastingSpellTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public CastingSpellTraitRequirement()
            : this(null)
        {
        }

        public CastingSpellTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Casting Spell Trait", Params)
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
            Spell CastSpell = Params.SpellCastContext.CastingSpellContext.CastSpell;
            foreach (string TraitPath in _TraitPaths.Split('|'))
            {
                if (TraitPath.Trim().Length > 0 && CastSpell.HasTrait(TraitPath.Trim()))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CastingSpellTraitRequirement NewRequirement = new CastingSpellTraitRequirement(Params);

            NewRequirement._TraitPaths = _TraitPaths;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CastingSpellTraitRequirement CopyRequirement = (CastingSpellTraitRequirement)Copy;

            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Traits")]
        [Description("The trait paths under Life Sim/Traits, separated by |.")]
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
