using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell puts armor on the creatures it affects while it lasts, as a ward of shimmering energy: an item bonus to AC and the most Dexterity they add to it,
    // worn with their unarmored proficiency (SpellArmor). Added at the Spell Cast moment; at a higher rank, a later activation describes it again.
    public sealed class SpellArmorEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Armor";

        private int _ItemBonus = 1;
        private int _DexterityCap = 5;
        private bool _AddsToWornArmor = false;

        public SpellArmorEffect()
            : base(Name, false)
        {
        }

        public SpellArmorEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ItemBonus = BR.ReadInt32();
            _DexterityCap = BR.ReadInt32();
            _AddsToWornArmor = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ItemBonus);
            BW.Write(_DexterityCap);
            BW.Write(_AddsToWornArmor);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.Armor = new SpellArmor(_ItemBonus, _DexterityCap, _AddsToWornArmor);

            return "Armor made by the spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellArmorEffect NewEffect = new SpellArmorEffect(Params);

            NewEffect._ItemBonus = _ItemBonus;
            NewEffect._DexterityCap = _DexterityCap;
            NewEffect._AddsToWornArmor = _AddsToWornArmor;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellArmorEffect CopyEffect = (SpellArmorEffect)Copy;

            _ItemBonus = CopyEffect._ItemBonus;
            _DexterityCap = CopyEffect._DexterityCap;
            _AddsToWornArmor = CopyEffect._AddsToWornArmor;
        }

        #region Properties

        [Category("Armor")]
        [Description("The item bonus to AC.")]
        [DefaultValue(1)]
        public int ItemBonus
        {
            get
            {
                return _ItemBonus;
            }
            set
            {
                _ItemBonus = value;
            }
        }

        [Category("Armor")]
        [Description("The highest Dexterity modifier added to AC.")]
        [DefaultValue(5)]
        public int DexterityCap
        {
            get
            {
                return _DexterityCap;
            }
            set
            {
                _DexterityCap = value;
            }
        }

        [Category("Armor")]
        [Description("True when its bonus adds up with the item bonus of the clothing worn, as a thick hide under a jacket with runes.")]
        [DefaultValue(false)]
        public bool AddsToWornArmor
        {
            get
            {
                return _AddsToWornArmor;
            }
            set
            {
                _AddsToWornArmor = value;
            }
        }

        #endregion
    }
}
