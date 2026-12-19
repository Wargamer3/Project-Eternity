using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An attack of the spell's battle form adds damage to its Strikes, such as 1d6 persistent poison on a stinger. The attack is the last one of that name the form got.
    // Added at the Spell Cast moment, after the attack.
    public sealed class SpellBattleFormAttackDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Battle Form Attack Damage";

        private string _AttackName = "Jaws";
        private int _DiceCount = 1;
        private int _DiceFaces = 6;
        private int _Flat = 0;
        private string _DamageType = "Poison";
        private string _When = "Hit";

        public SpellBattleFormAttackDamageEffect()
            : base(Name, false)
        {
        }

        public SpellBattleFormAttackDamageEffect(LifeSimCharacterParams Params)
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
            BattleForm Form = Params.SpellCastContext.LastingSpell.Form;
            for (int A = Form.ListAttack.Count - 1; A >= 0; A--)
            {
                if (Form.ListAttack[A].Name == _AttackName)
                {
                    DamagePacket ExtraDamage = new DamagePacket();
                    ExtraDamage.Count = _DiceCount;
                    ExtraDamage.Faces = _DiceFaces;
                    ExtraDamage.Flat = _Flat;
                    ExtraDamage.Type = _DamageType;
                    ExtraDamage.When = _When;
                    Form.ListAttack[A].ListExtraDamage.Add(ExtraDamage);
                    break;
                }
            }

            return _AttackName + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBattleFormAttackDamageEffect NewEffect = new SpellBattleFormAttackDamageEffect(Params);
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
            SpellBattleFormAttackDamageEffect CopyEffect = (SpellBattleFormAttackDamageEffect)Copy;
            _AttackName = CopyEffect._AttackName;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _Flat = CopyEffect._Flat;
            _DamageType = CopyEffect._DamageType;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Battle Form Attack")]
        [Description("Name of the form's attack that adds the damage.")]
        [DefaultValue("Jaws")]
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

        [Category("Battle Form Attack")]
        [Description("Number of damage dice.")]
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

        [Category("Battle Form Attack")]
        [Description("Faces of the damage dice.")]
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

        [Category("Battle Form Attack")]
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

        [Category("Battle Form Attack")]
        [Description("Damage type, such as Poison.")]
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

        [Category("Battle Form Attack")]
        [Description("When the damage applies: Hit on a hit, Critical on a critical hit only, Persistent as persistent damage on a hit.")]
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
