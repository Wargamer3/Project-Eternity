using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character has none of the traits, as an animist whose primary apparition is another one.
    public sealed class CharacterWithoutTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public CharacterWithoutTraitRequirement()
            : this(null)
        {
        }

        public CharacterWithoutTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Without Trait", Params)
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
            foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.BattleContext.Self.HasCreatureTrait(TraitPath))
                {
                    return false;
                }
            }

            return true;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterWithoutTraitRequirement NewRequirement = new CharacterWithoutTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterWithoutTraitRequirement CopyRequirement = (CharacterWithoutTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Trait")]
        [Description("The trait paths, separated by |.")]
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
