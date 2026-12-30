using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the version of the spell or the action that is used has one of the traits, as the ones its number of actions adds, or none of them when Excluded is true.
    public sealed class CastActionTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";
        private bool _Excluded = false;

        public CastActionTraitRequirement()
            : this(null)
        {
        }

        public CastActionTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Cast Action Trait", Params)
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
                if (SaveEffect.HasTraitName(Params.SpellCastContext.ListActionTraitPath, TraitPath))
                {
                    return !_Excluded;
                }
            }

            return _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CastActionTraitRequirement NewRequirement = new CastActionTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CastActionTraitRequirement CopyRequirement = (CastActionTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Cast")]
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

        [Category("Cast")]
        [Description("True for a cast with none of the traits.")]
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
