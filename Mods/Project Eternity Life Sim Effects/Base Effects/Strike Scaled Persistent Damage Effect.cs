using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike also deals persistent damage that grows with its weapon or with an attribute of the attacker, as venom that every die of a fang carries. Runs at the After
    // Strike Hit moment.
    public sealed class StrikeScaledPersistentDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Scaled Persistent Damage";

        private string _DamageType = "Poison";
        private int _DiceCount = 1;
        private int _DiceFaces = 4;
        private bool _PerWeaponDie = false;
        private PlayerCharacter.CharacterStats _Attribute = PlayerCharacter.CharacterStats.Free;
        private string _ConditionName = "";

        public StrikeScaledPersistentDamageEffect()
            : base(Name, false)
        {
        }

        public StrikeScaledPersistentDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _PerWeaponDie = BR.ReadBoolean();
            _Attribute = (PlayerCharacter.CharacterStats)BR.ReadByte();
            _ConditionName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_PerWeaponDie);
            BW.Write((byte)_Attribute);
            BW.Write(_ConditionName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            DamagePacket PersistentPacket = new DamagePacket();
            PersistentPacket.Count = _DiceCount;
            if (_PerWeaponDie)
            {
                PersistentPacket.Count = _DiceCount * Roll.WeaponDiceCount;
            }

            PersistentPacket.Faces = _DiceFaces;
            PersistentPacket.Flat = Params.BattleContext.Self.GetAttributeModifier(_Attribute);
            PersistentPacket.Type = _DamageType;
            PersistentPacket.When = "Persistent";
            if (_ConditionName.Length > 0)
            {
                PersistentPacket.LinkedCondition = new RollCondition { Name = _ConditionName, Clock = "Persistent" };
            }

            Roll.Packets.Add(PersistentPacket);
            return "Persistent " + _DamageType + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeScaledPersistentDamageEffect NewEffect = new StrikeScaledPersistentDamageEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._PerWeaponDie = _PerWeaponDie;
            NewEffect._Attribute = _Attribute;
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeScaledPersistentDamageEffect CopyEffect = (StrikeScaledPersistentDamageEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _PerWeaponDie = CopyEffect._PerWeaponDie;
            _Attribute = CopyEffect._Attribute;
            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Damage")]
        [Description("Type of the persistent damage.")]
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
        [Description("Number of dice, or of dice for each damage die of the weapon.")]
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
        [DefaultValue(4)]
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
        [Description("The number of dice is for each damage die of the weapon.")]
        [DefaultValue(false)]
        public bool PerWeaponDie
        {
            get
            {
                return _PerWeaponDie;
            }
            set
            {
                _PerWeaponDie = value;
            }
        }

        [Category("Damage")]
        [Description("The attribute modifier of the attacker added to the damage. Free for none.")]
        [DefaultValue(PlayerCharacter.CharacterStats.Free)]
        public PlayerCharacter.CharacterStats Attribute
        {
            get
            {
                return _Attribute;
            }
            set
            {
                _Attribute = value;
            }
        }

        [Category("Damage")]
        [Description("The condition, at 1, the target has until that damage ends, as Enfeebled. Empty for none.")]
        [DefaultValue("")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }
            set
            {
                _ConditionName = value;
            }
        }

        #endregion
    }
}
