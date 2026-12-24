using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One resistance of a bestiary entry: how much of the damage of a hit the creature doesn't take, and what gets through it.
    public sealed class BestiaryResistance
    {
        private string _Type;
        private int _Amount;
        private string _Exceptions;
        private bool _DoubledAgainstNonmagical;

        public BestiaryResistance()
        {
            _Type = "Physical";
            _Amount = 5;
            _Exceptions = string.Empty;
            _DoubledAgainstNonmagical = false;
        }

        public BestiaryResistance(BinaryReader BR)
            : this()
        {
            _Type = BR.ReadString();
            _Amount = BR.ReadInt32();
            _Exceptions = BR.ReadString();
            _DoubledAgainstNonmagical = BR.ReadBoolean();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Type);
            BW.Write(_Amount);
            BW.Write(_Exceptions);
            BW.Write(_DoubledAgainstNonmagical);
        }

        public override string ToString()
        {
            string Text = _Type + " " + _Amount;
            if (_Exceptions.Length > 0)
            {
                Text += " except " + _Exceptions;
            }

            return Text;
        }

        #region Properties

        [CategoryAttribute("Resistance"),
        DescriptionAttribute("What the creature resists: a type of damage such as Fire, Physical, Energy, All, Spells, Precision, Critical Hits, a material such as Silver, or a trait such as Water."),
        DefaultValueAttribute("Physical")]
        public string Type
        {
            get
            {
                return _Type;
            }
            set
            {
                _Type = value;
            }
        }

        [CategoryAttribute("Resistance"),
        DescriptionAttribute("The damage it prevents. Only the highest resistance counts against each type of damage."),
        DefaultValueAttribute(5)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        [CategoryAttribute("Resistance"),
        DescriptionAttribute("What gets through the resistance, separated by |, as Force|Ghost Touch|Spirit. A + joins the names one damage must all have, as Magical+Silver. Empty for nothing."),
        DefaultValueAttribute("")]
        public string Exceptions
        {
            get
            {
                return _Exceptions;
            }
            set
            {
                _Exceptions = value;
            }
        }

        [CategoryAttribute("Resistance"),
        DescriptionAttribute("The resistance is twice as high against damage that isn't magical, as the one of a ghost."),
        DefaultValueAttribute(false)]
        public bool DoubledAgainstNonmagical
        {
            get
            {
                return _DoubledAgainstNonmagical;
            }
            set
            {
                _DoubledAgainstNonmagical = value;
            }
        }

        #endregion
    }
}
