using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature that follows the character, such as an animal companion or a familiar. Its class is its progression and its ancestry its type, such as a horse.
    // With several types, the character chooses one, and the choice is saved under the companion's name like any level-up choice.
    public class UnlockableCompanion : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Companion";

        private string _CompanionName = "";
        private string _ClassPath = "";
        private string _AncestryPaths = "";
        // The names of the types listed so far, read once each.
        private readonly Dictionary<string, string> DicAncestryNameByPath;

        public UnlockableCompanion()
            : base(UnlockableTypeName)
        {
            DicAncestryNameByPath = new Dictionary<string, string>();
        }

        public override void Unlock()
        {
            PlayerCharacter CompanionMaster = Params.Owner;
            string[] ArrayAncestryPath = _AncestryPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (ArrayAncestryPath.Length == 1)
            {
                CompanionMaster.Companions.DefineCompanion(_CompanionName, _ClassPath, ArrayAncestryPath[0]);
                return;
            }

            LevelUpChoice AncestryChoice = new LevelUpChoice(_CompanionName);
            string Selection = CompanionMaster.GetLevelUpSelection(_CompanionName);
            foreach (string OfferedAncestryPath in ArrayAncestryPath)
            {
                if (OfferedAncestryPath == Selection)
                {
                    CompanionMaster.Companions.DefineCompanion(_CompanionName, _ClassPath, OfferedAncestryPath);
                }

                if (OfferedAncestryPath == Selection || CompanionMaster.ListsLevelUpOptions(_CompanionName))
                {
                    AncestryChoice.ListOption.Add(new LevelUpChoiceOption(OfferedAncestryPath, GetAncestryName(OfferedAncestryPath)));
                }
            }

            CompanionMaster.OfferLevelUpChoice(AncestryChoice);
        }

        private string GetAncestryName(string AncestryPath)
        {
            if (!DicAncestryNameByPath.ContainsKey(AncestryPath))
            {
                DicAncestryNameByPath.Add(AncestryPath, CharacterAncestry.ReadName(AncestryPath));
            }

            return DicAncestryNameByPath[AncestryPath];
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_CompanionName);
            BW.Write(_ClassPath);
            BW.Write(_AncestryPaths);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableCompanion { _CompanionName = _CompanionName, _ClassPath = _ClassPath, _AncestryPaths = _AncestryPaths };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableCompanion { _CompanionName = BR.ReadString(), _ClassPath = BR.ReadString(), _AncestryPaths = BR.ReadString() };
        }

        #region Properties

        [Category("Companion")]
        [Description("Name of the companion, such as Animal Companion. Feats that improve the companion and requirements that read it use this name, and it saves the type the character chooses.")]
        [DefaultValue("")]
        public string CompanionName
        {
            get
            {
                return _CompanionName;
            }

            set
            {
                _CompanionName = value;
            }
        }

        [Category("Companion")]
        [Description("Path of the class that gives the companion its progression, relative to Life Sim/Classes, without the file extension.")]
        [DefaultValue("")]
        public string ClassPath
        {
            get
            {
                return _ClassPath;
            }

            set
            {
                _ClassPath = value;
            }
        }

        [Category("Companion")]
        [Description("Paths of the companion types the character chooses from, relative to Life Sim/Ancestries, without the file extension, separated by |. With one path there is no choice.")]
        [DefaultValue("")]
        public string AncestryPaths
        {
            get
            {
                return _AncestryPaths;
            }

            set
            {
                _AncestryPaths = value;
            }
        }

        #endregion
    }
}
