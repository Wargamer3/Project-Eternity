using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell deals damage that grows with the level of its user, as a breath of 1d6 for each level. Added at the Spell Cast moment.
    public sealed class SpellDamagePerLevelEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damage Per Level";

        private int _DiceCountPerLevel = 1;
        private int _DiceFaces = 6;
        private int _FlatPerLevel = 0;
        private string _DamageType = "";
        private string _When = "Hit";
        private bool _Basic = false;

        public SpellDamagePerLevelEffect()
            : base(Name, false)
        {
        }

        public SpellDamagePerLevelEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCountPerLevel = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _FlatPerLevel = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _When = BR.ReadString();
            _Basic = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCountPerLevel);
            BW.Write(_DiceFaces);
            BW.Write(_FlatPerLevel);
            BW.Write(_DamageType);
            BW.Write(_When);
            BW.Write(_Basic);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int Level = SpellCastContext.LastingSpell.SpellUser.Level;
            DamagePacket SpellDamage = new DamagePacket();
            SpellDamage.Count = _DiceCountPerLevel * Level;
            SpellDamage.Faces = _DiceFaces;
            SpellDamage.Flat = _FlatPerLevel * Level;
            SpellDamage.Type = _DamageType;
            SpellDamage.When = _When;
            SpellDamage.Basic = _Basic;
            SpellDamage.IsMagical = true;
            SpellCastContext.ListDamage.Add(SpellDamage);
            return _DamageType;
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamagePerLevelEffect NewEffect = new SpellDamagePerLevelEffect(Params);
            NewEffect._DiceCountPerLevel = _DiceCountPerLevel;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._FlatPerLevel = _FlatPerLevel;
            NewEffect._DamageType = _DamageType;
            NewEffect._When = _When;
            NewEffect._Basic = _Basic;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamagePerLevelEffect CopyEffect = (SpellDamagePerLevelEffect)Copy;
            _DiceCountPerLevel = CopyEffect._DiceCountPerLevel;
            _DiceFaces = CopyEffect._DiceFaces;
            _FlatPerLevel = CopyEffect._FlatPerLevel;
            _DamageType = CopyEffect._DamageType;
            _When = CopyEffect._When;
            _Basic = CopyEffect._Basic;
        }

        #region Properties

        [Category("Damage")]
        [Description("Number of dice for each level.")]
        [DefaultValue(1)]
        public int DiceCountPerLevel
        {
            get
            {
                return _DiceCountPerLevel;
            }
            set
            {
                _DiceCountPerLevel = value;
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
        [Description("Damage without dice for each level.")]
        [DefaultValue(0)]
        public int FlatPerLevel
        {
            get
            {
                return _FlatPerLevel;
            }
            set
            {
                _FlatPerLevel = value;
            }
        }

        [Category("Damage")]
        [Description("Type of the damage.")]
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
        [Description("When it is dealt, as for Spell Damage: Hit deals it on a hit of a spell attack or on a failed save, Always on every degree.")]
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

        [Category("Damage")]
        [Description("Basic save damage: none on a critical success, half on a success, double on a critical failure.")]
        [DefaultValue(false)]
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
