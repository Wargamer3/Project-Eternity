using System.IO;
using System.ComponentModel;
using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Changes how much the spell stored, such as one more for each Strike that hits, or one less for a wisp it sends. What it stored is read by the Spell Stored
    // Damage requirement and let out by the Spell Discharges Stored Damage effect. Runs at the Spell Cast moment and at the moments of the lasting spell.
    public sealed class SpellChangesStoredDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Changes Stored Damage";

        private int _Amount = 1;
        private int _AmountPerHeighten = 0;
        private int _Maximum = 0;
        private int _MaximumPerHeighten = 0;
        private bool _StartsAgain = false;

        public SpellChangesStoredDamageEffect()
            : base(Name, false)
        {
        }

        public SpellChangesStoredDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Amount = BR.ReadInt32();
            _AmountPerHeighten = BR.ReadInt32();
            _Maximum = BR.ReadInt32();
            _MaximumPerHeighten = BR.ReadInt32();
            _StartsAgain = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Amount);
            BW.Write(_AmountPerHeighten);
            BW.Write(_Maximum);
            BW.Write(_MaximumPerHeighten);
            BW.Write(_StartsAgain);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            ActiveSpell LastingSpell = SpellCastContext.LastingSpell;
            int StoredDamage = LastingSpell.StoredDamage;
            if (_StartsAgain)
            {
                StoredDamage = 0;
            }

            StoredDamage = Math.Max(0, StoredDamage + _Amount + _AmountPerHeighten * SpellCastContext.HeightenSteps);
            if (_Maximum > 0)
            {
                StoredDamage = Math.Min(StoredDamage, _Maximum + _MaximumPerHeighten * SpellCastContext.HeightenSteps);
            }

            LastingSpell.StoredDamage = StoredDamage;
            return StoredDamage + " stored";
        }

        protected override BaseEffect DoCopy()
        {
            SpellChangesStoredDamageEffect NewEffect = new SpellChangesStoredDamageEffect(Params);
            NewEffect._Amount = _Amount;
            NewEffect._AmountPerHeighten = _AmountPerHeighten;
            NewEffect._Maximum = _Maximum;
            NewEffect._MaximumPerHeighten = _MaximumPerHeighten;
            NewEffect._StartsAgain = _StartsAgain;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellChangesStoredDamageEffect CopyEffect = (SpellChangesStoredDamageEffect)Copy;
            _Amount = CopyEffect._Amount;
            _AmountPerHeighten = CopyEffect._AmountPerHeighten;
            _Maximum = CopyEffect._Maximum;
            _MaximumPerHeighten = CopyEffect._MaximumPerHeighten;
            _StartsAgain = CopyEffect._StartsAgain;
        }

        #region Properties

        [Category("Stored Damage")]
        [Description("How much is added. Negative to spend it: the spell never stores less than 0.")]
        [DefaultValue(1)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        [Category("Stored Damage")]
        [Description("How much more is added for each heightened step.")]
        [DefaultValue(0)]
        public int AmountPerHeighten
        {
            get
            {
                return _AmountPerHeighten;
            }
            set
            {
                _AmountPerHeighten = value;
            }
        }

        [Category("Stored Damage")]
        [Description("The most the spell stores. 0 for no maximum.")]
        [DefaultValue(0)]
        public int Maximum
        {
            get
            {
                return _Maximum;
            }
            set
            {
                _Maximum = value;
            }
        }

        [Category("Stored Damage")]
        [Description("How much the maximum rises for each heightened step.")]
        [DefaultValue(0)]
        public int MaximumPerHeighten
        {
            get
            {
                return _MaximumPerHeighten;
            }
            set
            {
                _MaximumPerHeighten = value;
            }
        }

        [Category("Stored Damage")]
        [Description("The spell loses what it stored first.")]
        [DefaultValue(false)]
        public bool StartsAgain
        {
            get
            {
                return _StartsAgain;
            }
            set
            {
                _StartsAgain = value;
            }
        }

        #endregion
    }
}
