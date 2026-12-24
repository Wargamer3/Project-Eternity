using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell damages its own user on a degree of its attack or of the Strike it has its user make, as a blow of force that comes back. Added at the Spell Cast moment.
    public sealed class SpellDamagesUserEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Damages User";

        private int _DiceCount = 1;
        private int _DiceFaces = 8;
        private int _DiceCountPerHeighten = 0;
        private string _DamageType = "Force";
        private string _When = "CriticalFailure";

        public SpellDamagesUserEffect()
            : base(Name, false)
        {
        }

        public SpellDamagesUserEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _When = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_DiceCountPerHeighten);
            BW.Write(_DamageType);
            BW.Write(_When);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            DamagePacket UserDamage = new DamagePacket();
            UserDamage.Count = _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps;
            UserDamage.Faces = _DiceFaces;
            UserDamage.Type = _DamageType;
            UserDamage.When = _When;
            UserDamage.IsMagical = true;
            SpellCastContext.Outcome.ListSpellUserDamage.Add(UserDamage);
            return _DamageType + " to its user";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDamagesUserEffect NewEffect = new SpellDamagesUserEffect(Params);
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            NewEffect._DamageType = _DamageType;
            NewEffect._When = _When;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDamagesUserEffect CopyEffect = (SpellDamagesUserEffect)Copy;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
            _DamageType = CopyEffect._DamageType;
            _When = CopyEffect._When;
        }

        #region Properties

        [Category("Dice")]
        [Description("Number of dice at the rank of the spell.")]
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

        [Category("Dice")]
        [Description("Faces of each die.")]
        [DefaultValue(8)]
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

        [Category("Dice")]
        [Description("Dice added for each heightening step of the spell.")]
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
        [Description("The type of the damage.")]
        [DefaultValue("Force")]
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
        [Description("The degree of the spell attack or of the Strike at which the spell user takes the damage: CriticalFailure, Failure, Hit or Critical.")]
        [DefaultValue("CriticalFailure")]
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
