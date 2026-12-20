using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At a degree of its save, the attacker whose attack triggered the reaction spell takes damage if that attack roll ends at a degree or worse, as force
    // that lashes out at a blow fate turned against. The damage is heightened with the rank. Added at the Spell Cast moment of a spell cast as the reaction to an attack.
    public sealed class SpellAttackBacklashEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Attack Backlash";

        private string _When = "Failure";
        private StrikeDegree _MaxAttackDegree = StrikeDegree.CriticalFailure;
        private int _DiceCount = 3;
        private int _DiceFaces = 10;
        private int _DiceCountPerHeighten = 0;
        private string _DamageType = "Force";

        public SpellAttackBacklashEffect()
            : base(Name, false)
        {
        }

        public SpellAttackBacklashEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _MaxAttackDegree = (StrikeDegree)BR.ReadByte();
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
            _DamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write((byte)_MaxAttackDegree);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_DiceCountPerHeighten);
            BW.Write(_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            DamagePacket BacklashDamage = new DamagePacket();
            BacklashDamage.Count = _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps;
            BacklashDamage.Faces = _DiceFaces;
            BacklashDamage.Type = _DamageType;
            SpellCastContext.Outcome.ListAttackBacklash.Add(new SpellAttackBacklash(_When, _MaxAttackDegree, BacklashDamage));

            return "Attack backlash";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAttackBacklashEffect NewEffect = new SpellAttackBacklashEffect(Params);

            NewEffect._When = _When;
            NewEffect._MaxAttackDegree = _MaxAttackDegree;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            NewEffect._DamageType = _DamageType;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAttackBacklashEffect CopyEffect = (SpellAttackBacklashEffect)Copy;

            _When = CopyEffect._When;
            _MaxAttackDegree = CopyEffect._MaxAttackDegree;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Backlash")]
        [Description("Save degree that gives the backlash: Critical, Success, FailureOnly, Failure (both failures) or CriticalFailure.")]
        [DefaultValue("Failure")]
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

        [Category("Backlash")]
        [Description("The degree of the attack roll at or below which the attacker takes the damage, such as CriticalFailure or Failure.")]
        [DefaultValue(StrikeDegree.CriticalFailure)]
        public StrikeDegree MaxAttackDegree
        {
            get
            {
                return _MaxAttackDegree;
            }
            set
            {
                _MaxAttackDegree = value;
            }
        }

        [Category("Damage")]
        [Description("The number of damage dice.")]
        [DefaultValue(3)]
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
        [Description("The faces of each damage die.")]
        [DefaultValue(10)]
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
        [Description("The dice added for each heighten interval above the spell's rank.")]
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
        [Description("The type of the damage, such as Force.")]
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

        #endregion
    }
}
