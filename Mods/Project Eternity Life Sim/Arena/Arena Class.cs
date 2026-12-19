using System.IO;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A costume a fighter wears in an Outpost match. It changes the body's model, gives the passive bonuses and auras of its
    // traits and the active abilities on the ability keys; it gives no Pathfinder class.
    public sealed class ArenaClass
    {
        public enum Categories { Movement, Support, Tactical, Points, Utility }

        public const string ContentFolder = "Content/Life Sim/Arena Classes/";
        public const string FileExtension = ".peac";
        public const string ModelFolder = "Content/Life Sim/Characters/Models/";

        public readonly string RelativePath;
        // The traits, relative to Content/Life Sim/Traits without their extension. The editor fills it.
        public readonly List<string> ListTraitPath;
        // The traits read by LoadTraits, whose passive effects the wearer gets.
        public readonly List<Trait> ListTrait;

        private string _Name;
        private string _Description;
        private Categories _Category;
        private string _ModelPath;
        private List<ArenaClassAbility> _ListAbility;

        public ArenaClass()
        {
            _ListAbility = new List<ArenaClassAbility>();
            RelativePath = string.Empty;
            ListTraitPath = new List<string>();
            ListTrait = new List<Trait>();
            _Name = string.Empty;
            _Description = string.Empty;
            _Category = Categories.Movement;
            _ModelPath = string.Empty;
        }

        public ArenaClass(string RelativePath)
        {
            this.RelativePath = RelativePath;
            ListTraitPath = new List<string>();
            ListTrait = new List<Trait>();
            _ListAbility = new List<ArenaClassAbility>();
            using FileStream FS = new FileStream(ContentFolder + RelativePath + FileExtension, FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            _Name = BR.ReadString();
            _Description = BR.ReadString();
            _Category = (Categories)BR.ReadByte();
            _ModelPath = BR.ReadString();
            byte TraitCount = BR.ReadByte();
            for (int T = 0; T < TraitCount; ++T)
            {
                ListTraitPath.Add(BR.ReadString());
            }

            byte AbilityCount = BR.ReadByte();
            for (int A = 0; A < AbilityCount; ++A)
            {
                _ListAbility.Add(new ArenaClassAbility(BR));
            }
        }

        // Reads the traits for the game. The editor only needs their paths.
        public void LoadTraits()
        {
            ListTrait.Clear();
            foreach (string TraitPath in ListTraitPath)
            {
                ListTrait.Add(new Trait(TraitPath));
            }
        }

        public bool HasModel()
        {
            return !string.IsNullOrEmpty(_ModelPath);
        }

        public string GetModelFile()
        {
            return ModelFolder + _ModelPath;
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Description);
            BW.Write((byte)_Category);
            BW.Write(_ModelPath);
            BW.Write((byte)ListTraitPath.Count);
            foreach (string TraitPath in ListTraitPath)
            {
                BW.Write(TraitPath);
            }

            BW.Write((byte)_ListAbility.Count);
            foreach (ArenaClassAbility ActiveAbility in _ListAbility)
            {
                ActiveAbility.Write(BW);
            }
        }

        public override string ToString()
        {
            return _Name;
        }

        #region Properties

        [CategoryAttribute("Class"),
        DescriptionAttribute("The name shown when choosing a class."),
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

        [CategoryAttribute("Class"),
        DescriptionAttribute("What the class does, shown when choosing it."),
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

        [CategoryAttribute("Class"),
        DescriptionAttribute("The group the class is listed under: movement, support, tactical, points or utility."),
        DefaultValueAttribute(Categories.Movement)]
        public Categories Category
        {
            get
            {
                return _Category;
            }
            set
            {
                _Category = value;
            }
        }

        [CategoryAttribute("Costume"),
        DescriptionAttribute("The model the wearer's body takes, relative to Content/Life Sim/Characters/Models with its extension. Empty keeps the character's own model."),
        DefaultValueAttribute("")]
        public string ModelPath
        {
            get
            {
                return _ModelPath;
            }
            set
            {
                _ModelPath = value;
            }
        }

        [CategoryAttribute("Abilities"),
        DescriptionAttribute("The active abilities, in key order: the first is on the first ability key, the second on the second.")]
        public List<ArenaClassAbility> Abilities
        {
            get
            {
                return _ListAbility;
            }
            set
            {
                _ListAbility = value;
            }
        }

        #endregion
    }
}
