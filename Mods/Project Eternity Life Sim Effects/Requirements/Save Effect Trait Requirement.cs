using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the moments of the reactions to a save, valid when the effect saved against has one of the traits, compared by name, as an emotion effect or a poison,
    // or has none of them when Excluded.
    public sealed class SaveEffectTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";
        private bool _Excluded = false;

        public SaveEffectTraitRequirement()
            : this(null)
        {
        }

        public SaveEffectTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Save Effect Trait", Params)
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
            SaveEffect Effect = Params.SaveContext.Save.Effect;
            bool HasTrait = false;
            foreach (string ListedTraitPath in _TraitPaths.Split('|'))
            {
                if (ListedTraitPath.Trim().Length > 0 && Effect.HasTrait(ListedTraitPath.Trim()))
                {
                    HasTrait = true;
                }
            }

            return HasTrait != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            SaveEffectTraitRequirement NewRequirement = new SaveEffectTraitRequirement(Params);

            NewRequirement._TraitPaths = _TraitPaths;
            NewRequirement._Excluded = _Excluded;

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SaveEffectTraitRequirement CopyRequirement = (SaveEffectTraitRequirement)Copy;

            _TraitPaths = CopyRequirement._TraitPaths;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Save")]
        [Description("The trait paths, separated by |, such as Pathfinder 2e/Traits/Emotion. Only their names are compared.")]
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

        [Category("Save")]
        [Description("True when the effect must have none of the traits.")]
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
