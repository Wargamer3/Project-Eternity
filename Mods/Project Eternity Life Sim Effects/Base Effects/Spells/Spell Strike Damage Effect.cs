using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Adds damage to each Strike of the user of the spell for its duration.
    public sealed class SpellStrikeDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Damage";

        private int _DiceCount = 1;
        private int _DiceFaces = 6;
        private string _DamageType = "";
        private bool _IsMagical = true;

        public SpellStrikeDamageEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _IsMagical = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_DamageType);
            BW.Write(_IsMagical);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            DamagePacket StrikeDamage = new DamagePacket();
            StrikeDamage.Count = _DiceCount;
            StrikeDamage.Faces = _DiceFaces;
            StrikeDamage.Type = _DamageType;
            if (_DamageType.Length == 0)
            {
                StrikeDamage.Type = SpellCastContext.Choice;
            }

            StrikeDamage.IsMagical = _IsMagical;
            SpellCastContext.LastingSpell.ListStrikeDamage.Add(StrikeDamage);
            return "Strike damage " + _DiceCount + "d" + _DiceFaces + " " + StrikeDamage.Type;
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeDamageEffect NewEffect = new SpellStrikeDamageEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._DamageType = _DamageType;
            NewEffect._IsMagical = _IsMagical;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellStrikeDamageEffect CopyEffect = (SpellStrikeDamageEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _DamageType = CopyEffect._DamageType;
            _IsMagical = CopyEffect._IsMagical;
        }

        #region Properties

        [Category("Damage")]
        [Description("Number of dice added to each Strike.")]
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
        [Description("Faces of each die.")]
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
        [Description("Damage type of the added dice. Empty uses the option chosen for the cast.")]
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
        [Description("The added damage is magical.")]
        [DefaultValue(true)]
        public bool IsMagical
        {
            get
            {
                return _IsMagical;
            }
            set
            {
                _IsMagical = value;
            }
        }

        #endregion
    }
}
