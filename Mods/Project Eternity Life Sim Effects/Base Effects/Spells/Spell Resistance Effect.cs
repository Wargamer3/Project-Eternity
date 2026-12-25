using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives each creature the spell affects resistance to damage types for its duration, or to the one of them the damage that triggered the reaction spell dealt
    // the most of, as a body that adapts to the energy that harmed it.
    public sealed class SpellResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Resistance";

        private string _DamageTypes = "";
        private int _Amount = 0;
        private int _AmountPerHeighten = 0;
        private bool _AddsLevel = false;
        private bool _ChoosesTriggeringType = false;

        public SpellResistanceEffect()
            : base(Name, false)
        {
        }

        public SpellResistanceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _Amount = BR.ReadInt32();
            _AmountPerHeighten = BR.ReadInt32();
            _AddsLevel = BR.ReadBoolean();
            _ChoosesTriggeringType = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_Amount);
            BW.Write(_AmountPerHeighten);
            BW.Write(_AddsLevel);
            BW.Write(_ChoosesTriggeringType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            int Resistance = _Amount + _AmountPerHeighten * Params.SpellCastContext.HeightenSteps;
            if (_AddsLevel)
            {
                Resistance += Params.BattleContext.Self.Level;
            }

            List<string> ListDamageType = new List<string>();
            foreach (string DamageType in _DamageTypes.Split(','))
            {
                if (DamageType.Trim().Length > 0)
                {
                    ListDamageType.Add(DamageType.Trim());
                }
            }

            if (_ChoosesTriggeringType && Params.SpellCastContext.Trigger != null)
            {
                // A reaction to damage the creature would take answers it before any is taken.
                Dictionary<string, int> DicTriggeringDamageByType = Params.DamageContext.DicDamageTakenByType;
                if (DicTriggeringDamageByType.Count == 0)
                {
                    DicTriggeringDamageByType = Params.DamageContext.DicDamageByType;
                }

                string TriggeringType = SpellOutcomeRules.GetMostDamagingType(DicTriggeringDamageByType, string.Join("|", ListDamageType));
                ListDamageType.Clear();
                ListDamageType.Add(TriggeringType);
            }

            Params.SpellCastContext.LastingSpell.ListResistance.Add(new ActiveSpellResistance(ListDamageType, Resistance));
            return "Resistance " + Resistance + " to " + _DamageTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellResistanceEffect NewEffect = new SpellResistanceEffect(Params);
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._Amount = _Amount;
            NewEffect._AmountPerHeighten = _AmountPerHeighten;
            NewEffect._AddsLevel = _AddsLevel;
            NewEffect._ChoosesTriggeringType = _ChoosesTriggeringType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellResistanceEffect CopyEffect = (SpellResistanceEffect)Copy;
            _DamageTypes = CopyEffect._DamageTypes;
            _Amount = CopyEffect._Amount;
            _AmountPerHeighten = CopyEffect._AmountPerHeighten;
            _AddsLevel = CopyEffect._AddsLevel;
            _ChoosesTriggeringType = CopyEffect._ChoosesTriggeringType;
        }

        #region Properties

        [Category("Resistance")]
        [Description("Damage types resisted, separated by commas.")]
        [DefaultValue("")]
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
        [Description("Resistance to each damage type.")]
        [DefaultValue(0)]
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

        [Category("Resistance")]
        [Description("Resistance added for each heightening step of the spell.")]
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

        [Category("Resistance")]
        [Description("The level of the user is added to the resistance.")]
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
        [Description("True when the resistance counts only against the one listed type the damage that triggered the reaction spell dealt the most of, as energy that harmed its user.")]
        [DefaultValue(false)]
        public bool ChoosesTriggeringType
        {
            get
            {
                return _ChoosesTriggeringType;
            }
            set
            {
                _ChoosesTriggeringType = value;
            }
        }

        #endregion
    }
}
