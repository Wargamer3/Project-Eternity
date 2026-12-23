using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At a degree of its attack roll, the spell splashes damage on its target and on the creatures around it, as a ball of earth that bursts. The damage is rolled once and isn't doubled
    // on a critical hit.
    public sealed class SpellAttackSplashEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Attack Splash";

        private string _When = "Hit";
        private int _DiceCount = 1;
        private int _DiceFaces = 6;
        private int _Flat = 0;
        private int _DiceCountPerHeighten = 0;
        private int _FlatPerHeighten = 0;
        private string _DamageType = "Bludgeoning";
        private int _RangeFeet = 5;

        public SpellAttackSplashEffect()
            : base(Name, false)
        {
        }

        public SpellAttackSplashEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _Flat = BR.ReadInt32();
            _DiceCountPerHeighten = BR.ReadInt32();
            _FlatPerHeighten = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _RangeFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_Flat);
            BW.Write(_DiceCountPerHeighten);
            BW.Write(_FlatPerHeighten);
            BW.Write(_DamageType);
            BW.Write(_RangeFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            DamagePacket SplashDamage = new DamagePacket();
            SplashDamage.Count = _DiceCount + _DiceCountPerHeighten * SpellCastContext.HeightenSteps;
            SplashDamage.Faces = _DiceFaces;
            SplashDamage.Flat = _Flat + _FlatPerHeighten * SpellCastContext.HeightenSteps;
            SplashDamage.Type = _DamageType;
            SplashDamage.IsMagical = true;
            SpellCastContext.Outcome.ListSplash.Add(new SpellSplash(_When, SplashDamage, _RangeFeet));
            return "Splashes " + _DamageType + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAttackSplashEffect NewEffect = new SpellAttackSplashEffect(Params);
            NewEffect._When = _When;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._Flat = _Flat;
            NewEffect._DiceCountPerHeighten = _DiceCountPerHeighten;
            NewEffect._FlatPerHeighten = _FlatPerHeighten;
            NewEffect._DamageType = _DamageType;
            NewEffect._RangeFeet = _RangeFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAttackSplashEffect CopyEffect = (SpellAttackSplashEffect)Copy;
            _When = CopyEffect._When;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _Flat = CopyEffect._Flat;
            _DiceCountPerHeighten = CopyEffect._DiceCountPerHeighten;
            _FlatPerHeighten = CopyEffect._FlatPerHeighten;
            _DamageType = CopyEffect._DamageType;
            _RangeFeet = CopyEffect._RangeFeet;
        }

        #region Properties

        [Category("Splash")]
        [Description("The degree of the attack roll, or several separated by |: Hit, Critical, Failure.")]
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

        [Category("Splash")]
        [Description("How many dice of damage.")]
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

        [Category("Splash")]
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

        [Category("Splash")]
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

        [Category("Splash")]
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

        [Category("Splash")]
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

        [Category("Splash")]
        [Description("The type of the damage.")]
        [DefaultValue("Bludgeoning")]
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

        [Category("Splash")]
        [Description("How far from the target it reaches, in feet.")]
        [DefaultValue(5)]
        public int RangeFeet
        {
            get
            {
                return _RangeFeet;
            }
            set
            {
                _RangeFeet = value;
            }
        }

        #endregion
    }
}
