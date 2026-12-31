using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the action that makes the Strike has the trait, as a finisher. A plain Strike is made by no action.
    public sealed class StrikeActionTraitRequirement : LifeSimRequirement
    {
        private string _TraitPath = "";
        private bool _Excluded = false;

        public StrikeActionTraitRequirement()
            : this(null)
        {
        }

        public StrikeActionTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Action Trait", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPath = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            ActiveSpell MakingSpell = Params.BattleContext.Roll.MakingSpell;
            bool HasTrait = MakingSpell != null && SaveEffect.HasTraitName(MakingSpell.CastSpell.ListTraitsRelativePath, _TraitPath);
            return HasTrait != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeActionTraitRequirement NewRequirement = new StrikeActionTraitRequirement(Params);
            NewRequirement._TraitPath = _TraitPath;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            StrikeActionTraitRequirement CopyRequirement = (StrikeActionTraitRequirement)Copy;
            _TraitPath = CopyRequirement._TraitPath;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Strike")]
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

        [Category("Strike")]
        [Description("Valid for every other Strike instead.")]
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
