using System.IO;
using System.Text;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that hatches from an egg to guard an arena outpost. Its body comes from the bestiary; its hit points and its
    // arena weapon are its own. While it lives, its team holds the outpost.
    public sealed class ArenaCreature
    {
        public const string ContentFolder = "Content/Life Sim/Arena Creatures/";
        public const string FileExtension = ".peacr";

        public readonly string RelativePath;

        private string _Name;
        private string _Description;
        private string _BestiaryEntry;
        private int _HitPoints;
        private string _WeaponName;

        public ArenaCreature()
        {
            RelativePath = string.Empty;
            _Name = string.Empty;
            _Description = string.Empty;
            _BestiaryEntry = string.Empty;
            _HitPoints = 150;
            _WeaponName = string.Empty;
        }

        public ArenaCreature(string RelativePath)
        {
            this.RelativePath = RelativePath;
            using FileStream FS = new FileStream(ContentFolder + RelativePath + FileExtension, FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            _Name = BR.ReadString();
            _Description = BR.ReadString();
            _BestiaryEntry = BR.ReadString();
            _HitPoints = BR.ReadInt32();
            _WeaponName = BR.ReadString();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Description);
            BW.Write(_BestiaryEntry);
            BW.Write(_HitPoints);
            BW.Write(_WeaponName);
        }

        public override string ToString()
        {
            return _Name;
        }

        #region Properties

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The name shown in the match."),
        DefaultValueAttribute("")]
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

        [CategoryAttribute("Creature"),
        DescriptionAttribute("A note for the editor."),
        DefaultValueAttribute("")]
        public string Description
        {
            get
            {
                return _Description;
            }
            set
            {
                _Description = value;
            }
        }

        [CategoryAttribute("Body"),
        DescriptionAttribute("The bestiary entry the creature's body, model and name come from, relative to Content/Life Sim/Bestiary without its extension."),
        DefaultValueAttribute("")]
        public string BestiaryEntry
        {
            get
            {
                return _BestiaryEntry;
            }
            set
            {
                _BestiaryEntry = value;
            }
        }

        [CategoryAttribute("Fight"),
        DescriptionAttribute("The creature's hit points in the arena. The bestiary's hit points are not used."),
        DefaultValueAttribute(150)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }
            set
            {
                _HitPoints = value;
            }
        }

        [CategoryAttribute("Fight"),
        DescriptionAttribute("The arena weapon the creature swings, relative to Content/Life Sim/Arena Weapons without its extension."),
        DefaultValueAttribute("")]
        public string WeaponName
        {
            get
            {
                return _WeaponName;
            }
            set
            {
                _WeaponName = value;
            }
        }

        #endregion
    }
}
