using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character carries an item with one of the traits, as a potion.
    public sealed class CharacterCarriesTraitRequirement : LifeSimRequirement
    {
        private string _TraitPaths = "";

        public CharacterCarriesTraitRequirement()
            : this(null)
        {
        }

        public CharacterCarriesTraitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Carries Trait", Params)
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
                if (Params.BattleContext.Self.Inventory.GetCarriedItemsWithTrait(TraitPath).Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterCarriesTraitRequirement NewRequirement = new CharacterCarriesTraitRequirement(Params);
            NewRequirement._TraitPaths = _TraitPaths;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterCarriesTraitRequirement CopyRequirement = (CharacterCarriesTraitRequirement)Copy;
            _TraitPaths = CopyRequirement._TraitPaths;
        }

        #region Properties

        [Category("Items")]
        [Description("The traits, separated by |, as Potion|Elixir.")]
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
