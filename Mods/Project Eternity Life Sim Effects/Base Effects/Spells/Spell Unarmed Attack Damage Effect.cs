using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds damage to the unarmed attack of the name the spell gives, as the poison of its fangs. Runs at the Spell Cast moment, after the effect that gives the attack.
    public sealed class SpellUnarmedAttackDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Unarmed Attack Damage";

        private string _AttackName = "Fangs";
        private int _DiceCount = 1;
        private int _DiceFaces = 6;
        private int _Flat = 0;
        private string _DamageType = "Poison";
        private string _When = "Hit";

        public SpellUnarmedAttackDamageEffect()
            : base(Name, false)
        {
        }

        public SpellUnarmedAttackDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackName = BR.ReadString();
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _Flat = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttackName);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_Flat);
            BW.Write(_DamageType);
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (GivenUnarmedAttack GivenAttack in Params.SpellCastContext.LastingSpell.ListUnarmedAttack)
            {
                if (GivenAttack.Rules.Name == _AttackName)
                {
                    DamagePacket ExtraDamage = new DamagePacket();
                    ExtraDamage.Count = _DiceCount;
                    ExtraDamage.Faces = _DiceFaces;
                    ExtraDamage.Flat = _Flat;
                    ExtraDamage.Type = _DamageType;
                    ExtraDamage.When = _When;
                    GivenAttack.Rules.ListExtraDamage.Add(ExtraDamage);
                }
            }

            return _AttackName + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellUnarmedAttackDamageEffect NewEffect = new SpellUnarmedAttackDamageEffect(Params);
            NewEffect._AttackName = _AttackName;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._Flat = _Flat;
            NewEffect._DamageType = _DamageType;
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUnarmedAttackDamageEffect CopyEffect = (SpellUnarmedAttackDamageEffect)Copy;
            _AttackName = CopyEffect._AttackName;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _Flat = CopyEffect._Flat;
            _DamageType = CopyEffect._DamageType;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Attack")]
        [Description("Name of the attack that deals the damage.")]
        [DefaultValue("Fangs")]
        public string AttackName
        {
            get
            {
                return _AttackName;
            }
            set
            {
                _AttackName = value;
            }
        }

        [Category("Damage")]
        [Description("Number of dice.")]
        [DefaultValue(1)]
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
        [Description("Number of faces of each die.")]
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
        [Description("Damage added to the dice.")]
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
        [Description("Damage type.")]
        [DefaultValue("Poison")]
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
        [Description("Hit for damage dealt on a hit, Persistent for persistent damage, Critical for damage dealt on a critical hit only.")]
        [DefaultValue("Hit")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        #endregion
    }
}
