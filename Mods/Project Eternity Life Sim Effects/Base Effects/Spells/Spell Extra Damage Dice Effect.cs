using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The damage of a spell the character casts has more dice, of the die the spell uses, as while its body is a living flame. Runs at the Shapes Spell moment.
    public sealed class SpellExtraDamageDiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Extra Damage Dice";

        private int _DiceCount = 1;
        private string _DamageType = "";

        public SpellExtraDamageDiceEffect()
            : base(Name, false)
        {
        }

        public SpellExtraDamageDiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (DamagePacket SpellDamage in Params.SpellCastContext.ListDamage)
            {
                if (SpellDamage.When != "Persistent" && SpellDamage.Count > 0 && (_DamageType.Length == 0 || SpellDamage.Type == _DamageType))
                {
                    SpellDamage.Count += _DiceCount;
                    return _DiceCount + " more dice";
                }
            }

            return "No dice of this type";
        }

        protected override BaseEffect DoCopy()
        {
            SpellExtraDamageDiceEffect NewEffect = new SpellExtraDamageDiceEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DamageType = _DamageType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellExtraDamageDiceEffect CopyEffect = (SpellExtraDamageDiceEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Effects")]
        [Description("How many more dice.")]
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

        [Category("Effects")]
        [Description("The type of the damage that has them, as Fire. Empty for the first damage of the spell, whatever its type.")]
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

        #endregion
    }
}
