using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The elemental attributes and the anti-monster values a weapon or an attachment carries.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class WeaponAttributes
    {
        /// <summary>
        /// Attributes in the game's order: the five elements (fire, ice, thunder, wind, holy), then one anti-monster value per monster family.
        /// </summary>
        public const int ElementCount = 5;
        public const int AttributeCount = 15;

        private int _Fire;
        private int _Ice;
        private int _Thunder;
        private int _Wind;
        private int _Holy;
        private int _Dinosaur;
        private int _Undead;
        private int _Sea;
        private int _Stone;
        private int _Plant;
        private int _Beast;
        private int _Sky;
        private int _Metal;
        private int _Mimic;
        private int _Mage;

        public WeaponAttributes()
        {
        }

        public WeaponAttributes(BinaryReader BR)
        {
            _Fire = BR.ReadInt32();
            _Ice = BR.ReadInt32();
            _Thunder = BR.ReadInt32();
            _Wind = BR.ReadInt32();
            _Holy = BR.ReadInt32();
            _Dinosaur = BR.ReadInt32();
            _Undead = BR.ReadInt32();
            _Sea = BR.ReadInt32();
            _Stone = BR.ReadInt32();
            _Plant = BR.ReadInt32();
            _Beast = BR.ReadInt32();
            _Sky = BR.ReadInt32();
            _Metal = BR.ReadInt32();
            _Mimic = BR.ReadInt32();
            _Mage = BR.ReadInt32();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Fire);
            BW.Write(_Ice);
            BW.Write(_Thunder);
            BW.Write(_Wind);
            BW.Write(_Holy);
            BW.Write(_Dinosaur);
            BW.Write(_Undead);
            BW.Write(_Sea);
            BW.Write(_Stone);
            BW.Write(_Plant);
            BW.Write(_Beast);
            BW.Write(_Sky);
            BW.Write(_Metal);
            BW.Write(_Mimic);
            BW.Write(_Mage);
        }

        public void CopyFrom(WeaponAttributes Source)
        {
            _Fire = Source._Fire;
            _Ice = Source._Ice;
            _Thunder = Source._Thunder;
            _Wind = Source._Wind;
            _Holy = Source._Holy;
            _Dinosaur = Source._Dinosaur;
            _Undead = Source._Undead;
            _Sea = Source._Sea;
            _Stone = Source._Stone;
            _Plant = Source._Plant;
            _Beast = Source._Beast;
            _Sky = Source._Sky;
            _Metal = Source._Metal;
            _Mimic = Source._Mimic;
            _Mage = Source._Mage;
        }

        /// <summary>
        /// Attribute by its index in the game's order. Element E is index E; the anti-monster value of family F is ElementCount + F.
        /// </summary>
        public int GetValue(int AttributeIndex)
        {
            switch (AttributeIndex)
            {
                case 0:
                    return _Fire;

                case 1:
                    return _Ice;

                case 2:
                    return _Thunder;

                case 3:
                    return _Wind;

                case 4:
                    return _Holy;

                case 5:
                    return _Dinosaur;

                case 6:
                    return _Undead;

                case 7:
                    return _Sea;

                case 8:
                    return _Stone;

                case 9:
                    return _Plant;

                case 10:
                    return _Beast;

                case 11:
                    return _Sky;

                case 12:
                    return _Metal;

                case 13:
                    return _Mimic;

                case 14:
                    return _Mage;

                default:
                    return 0;
            }
        }

        public void SetValue(int AttributeIndex, int Value)
        {
            switch (AttributeIndex)
            {
                case 0:
                    _Fire = Value;
                    break;

                case 1:
                    _Ice = Value;
                    break;

                case 2:
                    _Thunder = Value;
                    break;

                case 3:
                    _Wind = Value;
                    break;

                case 4:
                    _Holy = Value;
                    break;

                case 5:
                    _Dinosaur = Value;
                    break;

                case 6:
                    _Undead = Value;
                    break;

                case 7:
                    _Sea = Value;
                    break;

                case 8:
                    _Stone = Value;
                    break;

                case 9:
                    _Plant = Value;
                    break;

                case 10:
                    _Beast = Value;
                    break;

                case 11:
                    _Sky = Value;
                    break;

                case 12:
                    _Metal = Value;
                    break;

                case 13:
                    _Mimic = Value;
                    break;

                case 14:
                    _Mage = Value;
                    break;
            }
        }

        public override string ToString()
        {
            return "Fire " + _Fire + ", Ice " + _Ice + ", Thunder " + _Thunder + ", Wind " + _Wind + ", Holy " + _Holy;
        }

        #region Properties

        [Category("Attributes"),
        Description("Fire attribute. Hits deal extra fire damage that grows with this value and the weapon's magic."),
        DefaultValue(0)]
        public int Fire
        {
            get
            {
                return _Fire;
            }
            set
            {
                _Fire = value;
            }
        }

        [Category("Attributes"),
        Description("Ice attribute. Hits deal extra ice damage that grows with this value and the weapon's magic."),
        DefaultValue(0)]
        public int Ice
        {
            get
            {
                return _Ice;
            }
            set
            {
                _Ice = value;
            }
        }

        [Category("Attributes"),
        Description("Thunder attribute. Hits deal extra thunder damage that grows with this value and the weapon's magic."),
        DefaultValue(0)]
        public int Thunder
        {
            get
            {
                return _Thunder;
            }
            set
            {
                _Thunder = value;
            }
        }

        [Category("Attributes"),
        Description("Wind attribute. Hits deal extra wind damage that grows with this value and the weapon's magic."),
        DefaultValue(0)]
        public int Wind
        {
            get
            {
                return _Wind;
            }
            set
            {
                _Wind = value;
            }
        }

        [Category("Attributes"),
        Description("Holy attribute. Hits deal extra holy damage that grows with this value and the weapon's magic."),
        DefaultValue(0)]
        public int Holy
        {
            get
            {
                return _Holy;
            }
            set
            {
                _Holy = value;
            }
        }

        [Category("Anti-Monster"),
        Description("Extra damage against dinosaur monsters."),
        DefaultValue(0)]
        public int Dinosaur
        {
            get
            {
                return _Dinosaur;
            }
            set
            {
                _Dinosaur = value;
            }
        }

        [Category("Anti-Monster"),
        Description("Extra damage against undead monsters."),
        DefaultValue(0)]
        public int Undead
        {
            get
            {
                return _Undead;
            }
            set
            {
                _Undead = value;
            }
        }

        [Category("Anti-Monster"),
        Description("Extra damage against sea monsters."),
        DefaultValue(0)]
        public int Sea
        {
            get
            {
                return _Sea;
            }
            set
            {
                _Sea = value;
            }
        }

        [Category("Anti-Monster"),
        Description("Extra damage against stone monsters."),
        DefaultValue(0)]
        public int Stone
        {
            get
            {
                return _Stone;
            }
            set
            {
                _Stone = value;
            }
        }

        [Category("Anti-Monster"),
        Description("Extra damage against plant monsters."),
        DefaultValue(0)]
        public int Plant
        {
            get
            {
                return _Plant;
            }
            set
            {
                _Plant = value;
            }
        }

        [Category("Anti-Monster"),
        Description("Extra damage against beast monsters."),
        DefaultValue(0)]
        public int Beast
        {
            get
            {
                return _Beast;
            }
            set
            {
                _Beast = value;
            }
        }

        [Category("Anti-Monster"),
        Description("Extra damage against flying monsters."),
        DefaultValue(0)]
        public int Sky
        {
            get
            {
                return _Sky;
            }
            set
            {
                _Sky = value;
            }
        }

        [Category("Anti-Monster"),
        Description("Extra damage against metal monsters."),
        DefaultValue(0)]
        public int Metal
        {
            get
            {
                return _Metal;
            }
            set
            {
                _Metal = value;
            }
        }

        [Category("Anti-Monster"),
        Description("Extra damage against mimic monsters."),
        DefaultValue(0)]
        public int Mimic
        {
            get
            {
                return _Mimic;
            }
            set
            {
                _Mimic = value;
            }
        }

        [Category("Anti-Monster"),
        Description("Extra damage against mage monsters."),
        DefaultValue(0)]
        public int Mage
        {
            get
            {
                return _Mage;
            }
            set
            {
                _Mage = value;
            }
        }

        #endregion
    }
}
