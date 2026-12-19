using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Makes the spell light an item its user carries for good, such as a gemstone: the carried items with one of the tags become the choices of the cast,
    // and the chosen copy sheds a magical light of the cast rank that never burns out. The spell can be cast outside an encounter.
    public sealed class SpellItemLightEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Item Light";

        private string _ItemTags = "";
        private int _BrightRadiusFeet = 20;
        private int _DimRadiusFeet = 20;

        public SpellItemLightEffect()
            : base(Name, false)
        {
        }

        public SpellItemLightEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ItemTags = BR.ReadString();
            _BrightRadiusFeet = BR.ReadInt32();
            _DimRadiusFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ItemTags);
            BW.Write(_BrightRadiusFeet);
            BW.Write(_DimRadiusFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellItemLight ItemLight = SpellCastContext.ItemLight;
            foreach (string ItemTag in _ItemTags.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                ItemLight.ListItemTag.Add(ItemTag);
            }

            ItemLight.BrightRadiusFeet = _BrightRadiusFeet;
            ItemLight.DimRadiusFeet = _DimRadiusFeet;
            foreach (string ItemPath in ItemLight.GetCarriedItemPaths(SpellCastContext.LastingSpell.SpellUser))
            {
                if (!SpellCastContext.ListCastChoice.Contains(ItemPath))
                {
                    SpellCastContext.ListCastChoice.Add(ItemPath);
                }
            }

            return "Item light";
        }

        protected override BaseEffect DoCopy()
        {
            SpellItemLightEffect NewEffect = new SpellItemLightEffect(Params);
            NewEffect._ItemTags = _ItemTags;
            NewEffect._BrightRadiusFeet = _BrightRadiusFeet;
            NewEffect._DimRadiusFeet = _DimRadiusFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellItemLightEffect CopyEffect = (SpellItemLightEffect)Copy;
            _ItemTags = CopyEffect._ItemTags;
            _BrightRadiusFeet = CopyEffect._BrightRadiusFeet;
            _DimRadiusFeet = CopyEffect._DimRadiusFeet;
        }

        #region Properties

        [Category("Item Light")]
        [Description("Tags, separated by |, of the carried items the spell can light, such as Gem/Greater Semiprecious.")]
        [DefaultValue("")]
        public string ItemTags
        {
            get
            {
                return _ItemTags;
            }
            set
            {
                _ItemTags = value;
            }
        }

        [Category("Item Light")]
        [Description("Radius of the bright light the item sheds, in feet.")]
        [DefaultValue(20)]
        public int BrightRadiusFeet
        {
            get
            {
                return _BrightRadiusFeet;
            }
            set
            {
                _BrightRadiusFeet = value;
            }
        }

        [Category("Item Light")]
        [Description("How far the dim light reaches beyond the bright light, in feet.")]
        [DefaultValue(20)]
        public int DimRadiusFeet
        {
            get
            {
                return _DimRadiusFeet;
            }
            set
            {
                _DimRadiusFeet = value;
            }
        }

        #endregion
    }
}
