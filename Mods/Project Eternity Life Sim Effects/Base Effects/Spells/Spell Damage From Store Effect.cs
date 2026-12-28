using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage comes from what the lasting spell, or the one that grants this action, has stored: a point, or a die, for each part of it. Runs at a moment of the spell
    // or at the Spell Cast moment of the action.
    public sealed class SpellDamageFromStoreEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage From Store";

        private string _DamageType = "Fire";
        private int _StoredPerUnit = 1;
        private int _DiceFaces = 0;
        private int _MaximumUnits = 0;
        private int _MaximumUnitsPerHeighten = 0;
        private bool _Basic = true;

        public SpellDamageFromStoreEffect()
            : base(Name, false)
        {
        }

        public SpellDamageFromStoreEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _StoredPerUnit = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _MaximumUnits = BR.ReadInt32();
            _MaximumUnitsPerHeighten = BR.ReadInt32();
            _Basic = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_StoredPerUnit);
            BW.Write(_DiceFaces);
            BW.Write(_MaximumUnits);
            BW.Write(_MaximumUnitsPerHeighten);
            BW.Write(_Basic);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell GivingSpell = SpellCastContext.GetGivingSpell();
            if (GivingSpell == null)
            {
                GivingSpell = SpellCastContext.LastingSpell;
            }

            int UnitCount = GivingSpell.StoredDamage / Math.Max(1, _StoredPerUnit);
            if (_MaximumUnits > 0)
            {
                UnitCount = Math.Min(UnitCount, _MaximumUnits + _MaximumUnitsPerHeighten * SpellCastContext.HeightenSteps);
            }

            if (UnitCount <= 0)
            {
                return "Nothing stored";
            }

            DamagePacket StoredDamage = new DamagePacket();
            StoredDamage.Type = _DamageType;
            StoredDamage.Basic = _Basic;
            if (_DiceFaces > 0)
            {
                StoredDamage.Count = UnitCount;
                StoredDamage.Faces = _DiceFaces;
            }
            else
            {
                StoredDamage.Flat = UnitCount;
            }

            SpellCastContext.ListDamage.Add(StoredDamage);
            return UnitCount + " from the store";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamageFromStoreEffect NewEffect = new SpellDamageFromStoreEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._StoredPerUnit = _StoredPerUnit;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._MaximumUnits = _MaximumUnits;
            NewEffect._MaximumUnitsPerHeighten = _MaximumUnitsPerHeighten;
            NewEffect._Basic = _Basic;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamageFromStoreEffect CopyEffect = (SpellDamageFromStoreEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _StoredPerUnit = CopyEffect._StoredPerUnit;
            _DiceFaces = CopyEffect._DiceFaces;
            _MaximumUnits = CopyEffect._MaximumUnits;
            _MaximumUnitsPerHeighten = CopyEffect._MaximumUnitsPerHeighten;
            _Basic = CopyEffect._Basic;
        }

        #region Properties

        [Category("Effects")]
        [Description("The damage type.")]
        [DefaultValue("Fire")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }

            set
            {
                _DamageType = value;
            }
        }

        [Category("Effects")]
        [Description("How much stored gives one point or one die, as 10 for a die for every 10.")]
        [DefaultValue(1)]
        public int StoredPerUnit
        {
            get
            {
                return _StoredPerUnit;
            }

            set
            {
                _StoredPerUnit = value;
            }
        }

        [Category("Effects")]
        [Description("The faces of each die. 0 for points without dice.")]
        [DefaultValue(0)]
        public int DiceFaces
        {
            get
            {
                return _DiceFaces;
            }

            set
            {
                _DiceFaces = value;
            }
        }

        [Category("Effects")]
        [Description("The most points or dice. 0 for no limit.")]
        [DefaultValue(0)]
        public int MaximumUnits
        {
            get
            {
                return _MaximumUnits;
            }

            set
            {
                _MaximumUnits = value;
            }
        }

        [Category("Effects")]
        [Description("Added to that limit for each heightening of the spell.")]
        [DefaultValue(0)]
        public int MaximumUnitsPerHeighten
        {
            get
            {
                return _MaximumUnitsPerHeighten;
            }

            set
            {
                _MaximumUnitsPerHeighten = value;
            }
        }

        [Category("Effects")]
        [Description("True for the damage of a basic save.")]
        [DefaultValue(true)]
        public bool Basic
        {
            get
            {
                return _Basic;
            }

            set
            {
                _Basic = value;
            }
        }

        #endregion
    }
}
