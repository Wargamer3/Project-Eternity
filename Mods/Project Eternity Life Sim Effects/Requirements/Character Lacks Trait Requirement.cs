using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character has none of the traits, as a class option it hasn't improved yet.
    public sealed class CharacterLacksTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public CharacterLacksTraitRequirement()
            : this(null)
        {
        }

        public CharacterLacksTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Lacks Trait", Params)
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
            CharacterLacksTraitRequirement NewRequirement = new CharacterLacksTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterLacksTraitRequirement CopyRequirement = (CharacterLacksTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Trait")]
        [Description("Paths of the traits under Life Sim/Traits, without the extension, separated by |.")]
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
