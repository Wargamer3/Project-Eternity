using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike also deals persistent damage.
    public sealed class StrikePersistentDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Persistent Damage";

        private string _DamageType = "";
        private int _DiceCount = 1;
        private int _DiceFaces = 4;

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
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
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
            Params.BattleContext.Roll.Packets.Add(PersistentPacket);

            return "Persistent " + _DamageType + " damage";
        }

        protected override BaseEffect DoCopy()
        {
            StrikePersistentDamageEffect NewEffect = new StrikePersistentDamageEffect(Params);

            NewEffect._DamageType = _DamageType;
            NewEffect._DiceCount = _DiceCount;
            NewEffect._DiceFaces = _DiceFaces;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikePersistentDamageEffect CopyEffect = (StrikePersistentDamageEffect)Copy;

            _DamageType = CopyEffect._DamageType;
            _DiceCount = CopyEffect._DiceCount;
            _DiceFaces = CopyEffect._DiceFaces;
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

        #endregion
    }
}
