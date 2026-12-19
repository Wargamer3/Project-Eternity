using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Damage of an affliction's stage, taken as a creature reaches the stage, or persistent damage it then starts taking.
    public class AfflictionDamage
    {
        private int _DiceCount;
        private int _DiceFaces;
        private int _Flat;
        private string _DamageType;
        private bool _Persistent;

        public AfflictionDamage()
        {
            _DiceCount = 1;
            _DiceFaces = 6;
            _DamageType = "Poison";
        }

        public AfflictionDamage(BinaryReader BR)
            : this()
        {
            _DiceCount = BR.ReadInt32();
            _DiceFaces = BR.ReadInt32();
            _Flat = BR.ReadInt32();
            _DamageType = BR.ReadString();
            _Persistent = BR.ReadBoolean();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_DiceCount);
            BW.Write(_DiceFaces);
            BW.Write(_Flat);
            BW.Write(_DamageType);
            BW.Write(_Persistent);
        }

        public DamagePacket CreatePacket()
        {
            DamagePacket Packet = new DamagePacket();
            Packet.Count = _DiceCount;
            Packet.Faces = _DiceFaces;
            Packet.Flat = _Flat;
            Packet.Type = _DamageType;
            if (_Persistent)
            {
                Packet.When = "Persistent";
            }

            return Packet;
        }

        public override string ToString()
        {
            string Text = _DiceCount + "d" + _DiceFaces + "+" + _Flat + " " + _DamageType;
            if (_Persistent)
            {
                Text += " persistent";
            }

            return Text;
        }

        #region Properties

        [Category("Damage")]
        [Description("How many dice the damage rolls.")]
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

        [Category("Damage")]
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

        [Category("Damage")]
        [Description("The type of the damage, such as Poison or Bleed.")]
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
        [Description("True for persistent damage the creature starts taking as it reaches the stage.")]
        [DefaultValue(false)]
        public bool Persistent
        {
            get
            {
                return _Persistent;
            }
            set
            {
                _Persistent = value;
            }
        }

        #endregion
    }
}
