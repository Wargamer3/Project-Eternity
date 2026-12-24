using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Damage of a type the Strike deals besides that of the weapon, such as the fire of a flaming weapon. Runs at the Before Strike Damage moment.
    public sealed class StrikeDamageDiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Damage Dice";

        private string _DamageType = "Fire";
        private int _DiceCount = 1;
        private int _DiceFaces = 6;
        private int _Flat = 0;
        private string _When = "Hit";
        private string _LinkedConditionName = "";
        private int _LinkedConditionValue = 1;
        private int _ArcCreatureCount = 0;
        private int _ArcRadiusFeet = 10;

        public StrikeDamageDiceEffect()
            : base(Name, false)
        {
        }

        public StrikeDamageDiceEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _Flat = BR.ReadInt32();
            _When = BR.ReadString();
            _LinkedConditionName = BR.ReadString();
            _LinkedConditionValue = BR.ReadInt32();
            _ArcCreatureCount = BR.ReadInt32();
            _ArcRadiusFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_Flat);
            BW.Write(_When);
            BW.Write(_LinkedConditionName);
            BW.Write(_LinkedConditionValue);
            BW.Write(_ArcCreatureCount);
            BW.Write(_ArcRadiusFeet);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            DamagePacket StrikeDamage = new DamagePacket();
            StrikeDamage.Count = _DiceCount;
            StrikeDamage.Faces = _DiceFaces;
            if (_DiceFaces == 0)
            {
                StrikeDamage.Faces = Params.BattleContext.Roll.DiceFaces;
            }

            StrikeDamage.Flat = _Flat;
            StrikeDamage.Type = _DamageType;
            if (_DamageType.Length == 0)
            {
                StrikeDamage.Type = Params.BattleContext.Roll.DamageType;
            }

            StrikeDamage.When = _When;
            StrikeDamage.ArcCreatureCount = _ArcCreatureCount;
            StrikeDamage.ArcRadiusFeet = _ArcRadiusFeet;
            if (_LinkedConditionName.Length > 0)
            {
                StrikeDamage.LinkedCondition = new RollCondition { Name = _LinkedConditionName, Value = _LinkedConditionValue, Clock = "Persistent" };
            }

            Params.BattleContext.Roll.Packets.Add(StrikeDamage);
            return _DamageType + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeDamageDiceEffect NewEffect = new StrikeDamageDiceEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._Flat = _Flat;
            NewEffect._When = _When;
            NewEffect._LinkedConditionName = _LinkedConditionName;
            NewEffect._LinkedConditionValue = _LinkedConditionValue;
            NewEffect._ArcCreatureCount = _ArcCreatureCount;
            NewEffect._ArcRadiusFeet = _ArcRadiusFeet;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeDamageDiceEffect CopyEffect = (StrikeDamageDiceEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _Flat = CopyEffect._Flat;
            _When = CopyEffect._When;
            _LinkedConditionName = CopyEffect._LinkedConditionName;
            _LinkedConditionValue = CopyEffect._LinkedConditionValue;
            _ArcCreatureCount = CopyEffect._ArcCreatureCount;
            _ArcRadiusFeet = CopyEffect._ArcRadiusFeet;
        }

        #region Properties

        [Category("Damage")]
        [Description("Type of the damage. Empty for the type of the Strike.")]
        [DefaultValue("Fire")]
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
        [Description("Faces of the dice. 0 for the damage dice of the weapon.")]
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
        [Description("Damage added to the dice, or dealt without any.")]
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
        [Description("Hit for damage every hit deals, doubled on a critical hit, Critical for damage only a critical hit deals, Persistent for persistent damage.")]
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

        [Category("Persistent Damage")]
        [Description("Condition the target has as long as the persistent damage lasts, such as Doomed. Empty for none.")]
        [DefaultValue("")]
        public string LinkedConditionName
        {
            get
            {
                return _LinkedConditionName;
            }
            set
            {
                _LinkedConditionName = value;
            }
        }

        [Category("Persistent Damage")]
        [Description("Value of that condition.")]
        [DefaultValue(1)]
        public int LinkedConditionValue
        {
            get
            {
                return _LinkedConditionValue;
            }
            set
            {
                _LinkedConditionValue = value;
            }
        }

        [Category("Arc")]
        [Description("On a critical hit, as much damage arcs from the target to this many enemies around it. 0 for none.")]
        [DefaultValue(0)]
        public int ArcCreatureCount
        {
            get
            {
                return _ArcCreatureCount;
            }
            set
            {
                _ArcCreatureCount = value;
            }
        }

        [Category("Arc")]
        [Description("How far from the target the damage arcs, in feet.")]
        [DefaultValue(10)]
        public int ArcRadiusFeet
        {
            get
            {
                return _ArcRadiusFeet;
            }
            set
            {
                _ArcRadiusFeet = value;
            }
        }

        #endregion
    }
}
