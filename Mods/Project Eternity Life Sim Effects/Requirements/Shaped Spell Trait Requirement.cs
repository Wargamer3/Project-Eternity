using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid when the spell has one of the traits, or none of them when Excluded is true.
    public sealed class ShapedSpellTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";
        private bool _Excluded = false;

        public ShapedSpellTraitRequirement()
            : this(null)
        {
        }

        public ShapedSpellTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Trait", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.SpellCastContext.CastSpell.HasTrait(TraitPath))
                {
                    return !_Excluded;
                }
            }

            return _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellTraitRequirement NewRequirement = new ShapedSpellTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapedSpellTraitRequirement CopyRequirement = (ShapedSpellTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Spell")]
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

        [Category("Spell")]
        [Description("True for a spell with none of the traits.")]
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
