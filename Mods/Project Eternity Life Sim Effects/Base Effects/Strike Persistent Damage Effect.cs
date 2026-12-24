using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike also deals persistent damage. Runs at the After Strike Hit moment.
    public sealed class StrikePersistentDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Persistent Damage";

        private string _DamageType = "";
        private int _DiceCount = 1;
        private int _DiceFaces = 4;
        private bool _AddsWeaponItemBonus = false;
        private int _SpeedPenaltyFeet = 0;

        public StrikePersistentDamageEffect()
            : base(Name, false)
        {
        }

        public StrikePersistentDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _AddsWeaponItemBonus = BR.ReadBoolean();
            _SpeedPenaltyFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_AddsWeaponItemBonus);
            BW.Write(_SpeedPenaltyFeet);
        }

        public override bool CanActivate()
        {
            return !string.IsNullOrWhiteSpace(_DamageType);
        }

        protected override string DoExecuteEffect()
        {
            DamagePacket PersistentPacket = new DamagePacket();
            PersistentPacket.Count = _DiceCount;
            PersistentPacket.Faces = _DiceFaces;
            PersistentPacket.Type = _DamageType;
            PersistentPacket.When = "Persistent";
            if (_AddsWeaponItemBonus)
            {
                PersistentPacket.Flat = Params.BattleContext.Roll.Potency;
            }

            if (_SpeedPenaltyFeet > 0)
            {
                PersistentPacket.LinkedCondition = new RollCondition { Name = "Reduced Speed", Speed = _SpeedPenaltyFeet, Clock = "Persistent" };
            }

            Params.BattleContext.Roll.Packets.Add(PersistentPacket);

            return "Persistent " + _DamageType + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            StrikePersistentDamageEffect NewEffect = new StrikePersistentDamageEffect(Params);

            NewEffect._DamageType = _DamageType;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;
            NewEffect._AddsWeaponItemBonus = _AddsWeaponItemBonus;
            NewEffect._SpeedPenaltyFeet = _SpeedPenaltyFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikePersistentDamageEffect CopyEffect = (StrikePersistentDamageEffect)Copy;

            _DamageType = CopyEffect._DamageType;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
            _AddsWeaponItemBonus = CopyEffect._AddsWeaponItemBonus;
            _SpeedPenaltyFeet = CopyEffect._SpeedPenaltyFeet;
        }

        #region Properties

        [Category("Rules")]
        [Description("Persistent damage type added after a damaging critical Strike.")]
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

        [Category("Rules")]
        [Description("Number of persistent damage dice.")]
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

        [Category("Rules")]
        [Description("Number of faces on each persistent damage die.")]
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

        [Category("Rules")]
        [Description("The damage also has the weapon's item bonus to attack rolls.")]
        [DefaultValue(false)]
        public bool AddsWeaponItemBonus
        {
            get
            {
                return _AddsWeaponItemBonus;
            }
            set
            {
                _AddsWeaponItemBonus = value;
            }
        }

        [Category("Rules")]
        [Description("Status penalty to the Speed of the target while it takes the damage, in feet.")]
        [DefaultValue(0)]
        public int SpeedPenaltyFeet
        {
            get
            {
                return _SpeedPenaltyFeet;
            }
            set
            {
                _SpeedPenaltyFeet = value;
            }
        }

        #endregion
    }
}
