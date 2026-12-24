using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One weakness of a bestiary entry: how much more damage the creature takes from a hit with it.
    public sealed class BestiaryWeakness
    {
        private string _Type;
        private int _Amount;

        public BestiaryWeakness()
        {
            _Type = "Fire";
            _Amount = 5;
        }

        public BestiaryWeakness(BinaryReader BR)
            : this()
        {
            _Type = BR.ReadString();
            _Amount = BR.ReadInt32();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Type);
            BW.Write(_Amount);
        }

        public override string ToString()
        {
            return _Type + " " + _Amount;
        }

        #region Properties

        [CategoryAttribute("Weakness"),
        DescriptionAttribute("What hurts the creature more: a type of damage such as Fire, a group of them such as Physical, a material such as Cold Iron, a trait such as Holy, Area Damage, Splash Damage, or a kind of weapon such as Axe Weapons."),
        DefaultValueAttribute("Fire")]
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

        [CategoryAttribute("Weakness"),
        DescriptionAttribute("The damage added to each hit it counts for."),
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

        #endregion
    }
}
