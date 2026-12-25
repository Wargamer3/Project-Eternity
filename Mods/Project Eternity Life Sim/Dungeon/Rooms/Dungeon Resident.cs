using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Who lives in a kind of room: every creature with a trait, or one creature of the bestiary.
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class DungeonResident
    {
        public enum Kinds { Trait, Creature }

        private Kinds _Kind;
        private string _Name;
        private int _Chance;
        private int _Count;

        public DungeonResident()
        {
            _Kind = Kinds.Trait;
            _Name = string.Empty;
            _Chance = 1;
        }

        public DungeonResident(Kinds Kind, string Name, int Chance, int Count)
        {
            _Kind = Kind;
            _Name = Name;
            _Chance = Chance;
            _Count = Count;
        }

        public DungeonResident(BinaryReader BR)
        {
            _Kind = Enum.GetValues<Kinds>()[BR.ReadByte()];
            _Name = BR.ReadString();
            _Chance = BR.ReadInt32();
            _Count = BR.ReadInt32();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Convert.ToByte(_Kind));
            BW.Write(_Name);
            BW.Write(_Chance);
            BW.Write(_Count);
        }

        // Whether the room always has it, whatever the level of the group.
        public bool IsAlwaysThere()
        {
            return _Kind == Kinds.Creature && _Name.Length > 0 && _Count > 0;
        }

        // Whether the creature is one of those.
        public bool Includes(BestiaryEntry Creature)
        {
            if (_Kind == Kinds.Creature)
            {
                return Creature.Name == _Name;
            }

            foreach (string TraitPath in Creature.GetAbilityPaths())
            {
                if (SaveEffect.GetTraitName(TraitPath) == _Name)
                {
                    return true;
                }
            }

            return false;
        }

        public override string ToString()
        {
            if (_Name.Length == 0)
            {
                return "Nobody yet";
            }

            if (IsAlwaysThere())
            {
                return _Count + " x " + _Name;
            }

            if (_Kind == Kinds.Trait)
            {
                return "Any " + _Name;
            }

            return _Name;
        }

        #region Properties

        [Category("Resident"),
        Description("Trait for every creature that has it, such as Skeleton. Creature for one creature of the bestiary."),
        DefaultValue(Kinds.Trait)]
        public Kinds Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                // The name was one of the other kind.
                if (value != _Kind)
                {
                    _Name = string.Empty;
                }

                _Kind = value;
            }
        }

        [Category("Resident"),
        Description("The name of the trait, or of the creature as the bestiary spells it."),
        DefaultValue(""),
        TypeConverter(typeof(DungeonResidentNameConverter))]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [Category("Resident"),
        Description("How often the room is theirs, next to the others of the list: 2 comes twice as often as 1."),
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

        [Category("Resident"),
        Description("Only for a creature. 0: it comes when it is near the level of the group, as many as the danger of the floor allows. More: the room always holds this many, whatever the level of"
            + " the group, and nobody but the residents with a count."),
        DefaultValue(0)]
        public int Count
        {
            get
            {
                return _Count;
            }
            set
            {
                _Count = Math.Max(0, value);
            }
        }

        #endregion
    }
}
