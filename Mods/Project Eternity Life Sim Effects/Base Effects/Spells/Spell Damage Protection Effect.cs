using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a reaction spell does for each creature it reaches against the damage of the effect that triggered it: a resistance to damage types, or to the one of
    // them the effect deals the most of, heightened with the rank and raised by the spell user's Strength modifier for a might that shields, precision damage
    // ignored, a part of the damage the spell user takes instead, and the prevented damage kept in the spell as a charge. The user's level can be added, as a
    // resistance equal to its level. Added at the Spell Cast moment.
    public sealed class SpellDamageProtectionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage Protection";

        private string _DamageTypes = "All";
        private bool _ChoosesOneType = false;
        private int _Resistance = 0;
        private int _ResistancePerHeighten = 0;
        private bool _AddsStrengthModifier = false;
        private bool _AddsLevel = false;
        private bool _IgnoresPrecision = false;
        private int _RedirectedDamage = 0;
        private int _RedirectedDamagePerHeighten = 0;
        private bool _StoresPrevented = false;

        public SpellDamageProtectionEffect()
            : base(Name, false)
        {
        }

        public SpellDamageProtectionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _ChoosesOneType = BR.ReadBoolean();
            _Resistance = BR.ReadInt32();
            _ResistancePerHeighten = BR.ReadInt32();
            _AddsStrengthModifier = BR.ReadBoolean();
            _AddsLevel = BR.ReadBoolean();
            _IgnoresPrecision = BR.ReadBoolean();
            _RedirectedDamage = BR.ReadInt32();
            _RedirectedDamagePerHeighten = BR.ReadInt32();
            _StoresPrevented = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_ChoosesOneType);
            BW.Write(_Resistance);
            BW.Write(_ResistancePerHeighten);
            BW.Write(_AddsStrengthModifier);
            BW.Write(_AddsLevel);
            BW.Write(_IgnoresPrecision);
            BW.Write(_RedirectedDamage);
            BW.Write(_RedirectedDamagePerHeighten);
            BW.Write(_StoresPrevented);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int Amount = _Resistance + _ResistancePerHeighten * SpellCastContext.HeightenSteps;
            if (_AddsStrengthModifier)
            {
                Amount += Params.BattleContext.Self.STR;
            }

            if (_AddsLevel)
            {
                Amount += Params.BattleContext.Self.Level;
            }

            int Redirected = _RedirectedDamage + _RedirectedDamagePerHeighten * SpellCastContext.HeightenSteps;
            SpellCastContext.Outcome.ListDamageProtection.Add(new SpellDamageProtection(_DamageTypes, _ChoosesOneType, Amount, _IgnoresPrecision, Redirected, _StoresPrevented));

            return "Damage protection";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamageProtectionEffect NewEffect = new SpellDamageProtectionEffect(Params);

            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._ChoosesOneType = _ChoosesOneType;
            NewEffect._Resistance = _Resistance;
            NewEffect._ResistancePerHeighten = _ResistancePerHeighten;
            NewEffect._AddsStrengthModifier = _AddsStrengthModifier;
            NewEffect._AddsLevel = _AddsLevel;
            NewEffect._IgnoresPrecision = _IgnoresPrecision;
            NewEffect._RedirectedDamage = _RedirectedDamage;
            NewEffect._RedirectedDamagePerHeighten = _RedirectedDamagePerHeighten;
            NewEffect._StoresPrevented = _StoresPrevented;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamageProtectionEffect CopyEffect = (SpellDamageProtectionEffect)Copy;

            _DamageTypes = CopyEffect._DamageTypes;
            _ChoosesOneType = CopyEffect._ChoosesOneType;
            _Resistance = CopyEffect._Resistance;
            _ResistancePerHeighten = CopyEffect._ResistancePerHeighten;
            _AddsStrengthModifier = CopyEffect._AddsStrengthModifier;
            _AddsLevel = CopyEffect._AddsLevel;
            _IgnoresPrecision = CopyEffect._IgnoresPrecision;
            _RedirectedDamage = CopyEffect._RedirectedDamage;
            _RedirectedDamagePerHeighten = CopyEffect._RedirectedDamagePerHeighten;
            _StoresPrevented = CopyEffect._StoresPrevented;
        }

        #region Properties

        [Category("Resistance")]
        [Description("The damage types, separated by |, such as Fire, Acid|Cold|Electricity|Fire, Physical, Energy or All.")]
        [DefaultValue("All")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }
            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Resistance")]
        [Description("True when the resistance counts against only the one listed type the effect deals the most of.")]
        [DefaultValue(false)]
        public bool ChoosesOneType
        {
            get
            {
                return _ChoosesOneType;
            }
            set
            {
                _ChoosesOneType = value;
            }
        }

        [Category("Resistance")]
        [Description("The resistance against the effect's damage.")]
        [DefaultValue(0)]
        public int Resistance
        {
            get
            {
                return _Resistance;
            }
            set
            {
                _Resistance = value;
            }
        }

        [Category("Resistance")]
        [Description("The resistance added for each heighten interval above the spell's rank.")]
        [DefaultValue(0)]
        public int ResistancePerHeighten
        {
            get
            {
                return _ResistancePerHeighten;
            }
            set
            {
                _ResistancePerHeighten = value;
            }
        }

        [Category("Resistance")]
        [Description("True when the spell user's Strength modifier is added to the resistance.")]
        [DefaultValue(false)]
        public bool AddsStrengthModifier
        {
            get
            {
                return _AddsStrengthModifier;
            }
            set
            {
                _AddsStrengthModifier = value;
            }
        }

        [Category("Resistance")]
        [Description("True when the spell user's level is added to the resistance, as a resistance equal to its level.")]
        [DefaultValue(false)]
        public bool AddsLevel
        {
            get
            {
                return _AddsLevel;
            }
            set
            {
                _AddsLevel = value;
            }
        }

        [Category("Resistance")]
        [Description("True when the creature ignores the effect's precision damage.")]
        [DefaultValue(false)]
        public bool IgnoresPrecision
        {
            get
            {
                return _IgnoresPrecision;
            }
            set
            {
                _IgnoresPrecision = value;
            }
        }

        [Category("Redirect")]
        [Description("How much of the damage the creature takes after its resistances the spell user takes instead, without its own defenses.")]
        [DefaultValue(0)]
        public int RedirectedDamage
        {
            get
            {
                return _RedirectedDamage;
            }
            set
            {
                _RedirectedDamage = value;
            }
        }

        [Category("Redirect")]
        [Description("The damage taken instead added for each heighten interval above the spell's rank.")]
        [DefaultValue(0)]
        public int RedirectedDamagePerHeighten
        {
            get
            {
                return _RedirectedDamagePerHeighten;
            }
            set
            {
                _RedirectedDamagePerHeighten = value;
            }
        }

        [Category("Charge")]
        [Description("True when the damage the resistance prevents is kept in the spell as a charge, for an attack it grants.")]
        [DefaultValue(false)]
        public bool StoresPrevented
        {
            get
            {
                return _StoresPrevented;
            }
            set
            {
                _StoresPrevented = value;
            }
        }

        #endregion
    }
}
