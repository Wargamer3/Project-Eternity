using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the character wears armor of one of these categories, or none of them. Without armor it counts as Unarmored.
    public sealed class CharacterArmorCategoryRequirement : LifeSimRequirement
    {
        private string _Categories = "";
        private bool _Excluded = false;

        public CharacterArmorCategoryRequirement()
            : this(null)
        {
        }

        public CharacterArmorCategoryRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Armor Category", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Categories = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Categories);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            string WornCategory = "Unarmored";
            Armor WornArmor = Params.BattleContext.Self.Combat.WornArmor;
            if (WornArmor != null)
            {
                WornCategory = WornArmor.Category;
            }

            return BattleCondition.Listed(_Categories, WornCategory) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterArmorCategoryRequirement NewRequirement = new CharacterArmorCategoryRequirement(Params);
            NewRequirement._Categories = _Categories;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterArmorCategoryRequirement CopyRequirement = (CharacterArmorCategoryRequirement)Copy;
            _Categories = CopyRequirement._Categories;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Character")]
        [Description("The categories, separated by commas, such as Heavy.")]
        [DefaultValue("")]
        public string Categories
        {
            get
            {
                return _Categories;
            }
            set
            {
                _Categories = value;
            }
        }

        [Category("Character")]
        [Description("Valid when the armor is of none of them instead.")]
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
