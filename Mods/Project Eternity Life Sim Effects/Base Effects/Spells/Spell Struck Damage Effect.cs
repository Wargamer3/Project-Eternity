using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strikes that hit a creature the spell affects deal more damage, as those on a frightened creature whose wounds hurt more.
    public sealed class SpellStruckDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Struck Damage";

        private int _DiceCount = 0;
        private int _DiceFaces = 6;
        private int _Flat = 0;
        private int _DiceCountPerHeighten = 0;
        private int _FlatPerHeighten = 0;
        private string _DamageType = "";
        private bool _IsPersistent = false;
        private ActiveSpellMarkModifier.Beneficiaries _Striker = ActiveSpellMarkModifier.Beneficiaries.Everyone;
        private string _NeededConditionName = "";
        private int _MinimumDamage = 0;
        private string _StrikeDamageTypes = "";
        private bool _OncePerRound = false;
        private bool _EndsSpell = false;

        public SpellStruckDamageEffect()
            : base(Name, false)
        {
        }

        public SpellStruckDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _Flat = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
            _FlatPerHeighten = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _IsPersistent = BR.ReadBoolean();
            _Striker = (ActiveSpellMarkModifier.Beneficiaries)BR.ReadByte();
            _NeededConditionName = BR.ReadString();
            _MinimumDamage = BR.ReadInt32();
            _StrikeDamageTypes = BR.ReadString();
            _OncePerRound = BR.ReadBoolean();
            _EndsSpell = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_Flat);
            BW.Write(_DiceCountPerHeighten);
            BW.Write(_FlatPerHeighten);
            BW.Write(_DamageType);
            BW.Write(_IsPersistent);
            BW.Write((byte)_Striker);
            BW.Write(_NeededConditionName);
            BW.Write(_MinimumDamage);
            BW.Write(_StrikeDamageTypes);
            BW.Write(_OncePerRound);
            BW.Write(_EndsSpell);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            DamagePacket AddedDamage = new DamagePacket();
            AddedDamage.Count = _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps;
            AddedDamage.Faces = _DiceFaces;
            AddedDamage.Flat = _Flat + _FlatPerHeighten * SpellCastContext.HeightenSteps;
            AddedDamage.Type = _DamageType;
            AddedDamage.IsMagical = true;
            if (_IsPersistent)
            {
                AddedDamage.When = "Persistent";
            }

            SpellCastContext.LastingSpell.ListStruckDamage.Add(new ActiveSpellStruckDamage(AddedDamage, _Striker, _NeededConditionName, _MinimumDamage, _StrikeDamageTypes, _OncePerRound, _EndsSpell));
            return "More damage from the Strikes that hit it";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStruckDamageEffect NewEffect = new SpellStruckDamageEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._Flat = _Flat;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            NewEffect._FlatPerHeighten = _FlatPerHeighten;
            NewEffect._DamageType = _DamageType;
            NewEffect._IsPersistent = _IsPersistent;
            NewEffect._Striker = _Striker;
            NewEffect._NeededConditionName = _NeededConditionName;
            NewEffect._MinimumDamage = _MinimumDamage;
            NewEffect._StrikeDamageTypes = _StrikeDamageTypes;
            NewEffect._OncePerRound = _OncePerRound;
            NewEffect._EndsSpell = _EndsSpell;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStruckDamageEffect CopyEffect = (SpellStruckDamageEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _Flat = CopyEffect._Flat;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
            _FlatPerHeighten = CopyEffect._FlatPerHeighten;
            _DamageType = CopyEffect._DamageType;
            _IsPersistent = CopyEffect._IsPersistent;
            _Striker = CopyEffect._Striker;
            _NeededConditionName = CopyEffect._NeededConditionName;
            _MinimumDamage = CopyEffect._MinimumDamage;
            _StrikeDamageTypes = CopyEffect._StrikeDamageTypes;
            _OncePerRound = CopyEffect._OncePerRound;
            _EndsSpell = CopyEffect._EndsSpell;
        }

        #region Properties

        [Category("Damage")]
        [Description("How many dice it adds.")]
        [DefaultValue(0)]
        public int DiceCount
        {
            get
            {
                return _DiceCount;
            }
            set
            {
                _DiceCount = value;
            }
        }

        [Category("Damage")]
        [Description("How many faces each die has.")]
        [DefaultValue(6)]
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

        [Category("Damage")]
        [Description("The damage added to the dice.")]
        [DefaultValue(0)]
        public int Flat
        {
            get
            {
                return _Flat;
            }
            set
            {
                _Flat = value;
            }
        }

        [Category("Damage")]
        [Description("How many dice each heightening adds.")]
        [DefaultValue(0)]
        public int DiceCountPerHeighten
        {
            get
            {
                return _DiceCountPerHeighten;
            }
            set
            {
                _DiceCountPerHeighten = value;
            }
        }

        [Category("Damage")]
        [Description("How much each heightening adds to the flat damage.")]
        [DefaultValue(0)]
        public int FlatPerHeighten
        {
            get
            {
                return _FlatPerHeighten;
            }
            set
            {
                _FlatPerHeighten = value;
            }
        }

        [Category("Damage")]
        [Description("The type of the damage. Empty for the type of the Strike.")]
        [DefaultValue("")]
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

        [Category("Damage")]
        [Description("True for persistent damage.")]
        [DefaultValue(false)]
        public bool IsPersistent
        {
            get
            {
                return _IsPersistent;
            }
            set
            {
                _IsPersistent = value;
            }
        }

        [Category("Strike")]
        [Description("Whose Strikes: the spell user, the spell user and its allies, its allies only, or everyone.")]
        [DefaultValue(ActiveSpellMarkModifier.Beneficiaries.Everyone)]
        public ActiveSpellMarkModifier.Beneficiaries Striker
        {
            get
            {
                return _Striker;
            }
            set
            {
                _Striker = value;
            }
        }

        [Category("Strike")]
        [Description("The condition the creature must have for the damage to be added, as one only a failed save gives. Empty for none.")]
        [DefaultValue("")]
        public string NeededConditionName
        {
            get
            {
                return _NeededConditionName;
            }
            set
            {
                _NeededConditionName = value;
            }
        }

        [Category("Strike")]
        [Description("The least damage the Strike must deal by itself.")]
        [DefaultValue(0)]
        public int MinimumDamage
        {
            get
            {
                return _MinimumDamage;
            }
            set
            {
                _MinimumDamage = value;
            }
        }

        [Category("Strike")]
        [Description("The types of damage, separated by |, one of which the Strike must deal. Empty for any.")]
        [DefaultValue("")]
        public string StrikeDamageTypes
        {
            get
            {
                return _StrikeDamageTypes;
            }
            set
            {
                _StrikeDamageTypes = value;
            }
        }

        [Category("Strike")]
        [Description("True for the first such Strike of each round only.")]
        [DefaultValue(false)]
        public bool OncePerRound
        {
            get
            {
                return _OncePerRound;
            }
            set
            {
                _OncePerRound = value;
            }
        }

        [Category("Strike")]
        [Description("True when the spell ends for the creature once a Strike added the damage.")]
        [DefaultValue(false)]
        public bool EndsSpell
        {
            get
            {
                return _EndsSpell;
            }
            set
            {
                _EndsSpell = value;
            }
        }

        #endregion
    }
}
