using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character carries enough items of some names or categories, as a healer's toolkit or two gems.
    public sealed class CharacterCarriesItemsRequirement : LifeSimRequirement
    {
        private string _ItemNames = "";
        private string _Categories = "";
        private int _Count = 1;
        private bool _Excluded = false;

        public CharacterCarriesItemsRequirement()
            : this(null)
        {
        }

        public CharacterCarriesItemsRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Carries Items", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ItemNames = BR.ReadString();
            _Categories = BR.ReadString();
            _Count = BR.ReadInt32();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ItemNames);
            BW.Write(_Categories);
            BW.Write(_Count);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Self.Inventory.CarriesItems(_ItemNames, _Categories, _Count) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterCarriesItemsRequirement NewRequirement = new CharacterCarriesItemsRequirement(Params);
            NewRequirement._ItemNames = _ItemNames;
            NewRequirement._Categories = _Categories;
            NewRequirement._Count = _Count;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterCarriesItemsRequirement CopyRequirement = (CharacterCarriesItemsRequirement)Copy;
            _ItemNames = CopyRequirement._ItemNames;
            _Categories = CopyRequirement._Categories;
            _Count = CopyRequirement._Count;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Items")]
        [Description("The names of the items, separated by |.")]
        [DefaultValue("")]
        public string ItemNames
        {
            get
            {
                return _ItemNames;
            }

            set
            {
                _ItemNames = value;
            }
        }

        [Category("Items")]
        [Description("The categories of the items, separated by |, as Gem for every gem or Gem/Greater Precious.")]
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

        [Category("Items")]
        [Description("How many it must carry in all.")]
        [DefaultValue(1)]
        public int Count
        {
            get
            {
                return _Count;
            }

            set
            {
                _Count = value;
            }
        }

        [Category("Items")]
        [Description("Valid when it doesn't carry them instead.")]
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
