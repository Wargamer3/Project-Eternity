using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something the chests of a kind of room hold: anything of a kind near the level of the group, or always the same thing.
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class DungeonTreasureChoice
    {
        private DungeonTreasure.Kinds _Kind;
        private string _Gear;
        private int _Chance;

        public DungeonTreasureChoice()
        {
            _Gear = string.Empty;
            _Chance = 1;
        }

        public DungeonTreasureChoice(DungeonTreasure.Kinds Kind, int Chance)
        {
            _Kind = Kind;
            _Gear = string.Empty;
            _Chance = Chance;
        }

        public DungeonTreasureChoice(string Gear, int Chance)
        {
            _Gear = Gear;
            _Chance = Chance;
        }

        public DungeonTreasureChoice(BinaryReader BR)
        {
            _Kind = Enum.GetValues<DungeonTreasure.Kinds>()[BR.ReadByte()];
            _Gear = BR.ReadString();
            _Chance = BR.ReadInt32();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_Kind));
            BW.Write(_Gear);
            BW.Write(_Chance);
        }

        public override string ToString()
        {
            if (_Gear.Length > 0)
            {
                return _Gear;
            }

            return "Any " + _Kind;
        }

        #region Properties

        [Category("Treasure"),
        Description("The kind of thing the chest holds, near the level of the group. Not read when Gear names something."),
        DefaultValue(DungeonTreasure.Kinds.Gem)]
        public DungeonTreasure.Kinds Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
            }
        }

        [Category("Treasure"),
        Description("Something the chest holds whatever the level of the group, such as Weapons/Pathfinder 2e/Specific Magic Weapons/Flame Tongue. Empty: anything of the kind."),
        DefaultValue(""),
        TypeConverter(typeof(DungeonGearConverter))]
        public string Gear
        {
            get
            {
                return _Gear;
            }
            set
            {
                _Gear = value;
            }
        }

        [Category("Treasure"),
        Description("How often a chest holds it, next to the others of the list: 2 comes twice as often as 1."),
        DefaultValue(1)]
        public int Chance
        {
            get
            {
                return _Chance;
            }
            set
            {
                _Chance = Math.Max(1, value);
            }
        }

        #endregion
    }
}
