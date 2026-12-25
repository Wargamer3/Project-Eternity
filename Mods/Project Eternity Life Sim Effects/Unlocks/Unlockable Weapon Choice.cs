using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one base weapon, for a feat that trains the character with it (Passive Chosen Weapon Training).
    public class UnlockableWeaponChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Weapon Choice";
        private const string WeaponRootFolder = "Content/Life Sim/Weapons/";
        private const string WeaponExtension = ".pew";

        private string _ChoiceName = "";
        private string _WeaponFolder = "";

        public UnlockableWeaponChoice()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter WeaponUser = Params.Owner;
            LevelUpChoice WeaponChoice = new LevelUpChoice(_ChoiceName);
            List<string> ListWeaponPath = new List<string>();
            foreach (string FilePath in Directory.EnumerateFiles(WeaponRootFolder + _WeaponFolder, "*" + WeaponExtension))
            {
                ListWeaponPath.Add(_WeaponFolder + "/" + Path.GetFileNameWithoutExtension(FilePath));
            }

            ListWeaponPath.Sort(StringComparer.Ordinal);
            foreach (string WeaponPath in ListWeaponPath)
            {
                WeaponChoice.ListOption.Add(new LevelUpChoiceOption(WeaponPath, GetWeaponName(WeaponPath)));
            }

            WeaponUser.OfferLevelUpChoice(WeaponChoice);
            if (WeaponChoice.Allows(WeaponUser.GetLevelUpSelection(_ChoiceName)) && !WeaponUser.IsLevelUpChoiceApplied(_ChoiceName))
            {
                WeaponUser.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        // The name of the file without what tells it from another one, as Aldori Dueling Sword for Aldori Dueling Sword [AoN 405].
        private static string GetWeaponName(string WeaponPath)
        {
            string WeaponName = Path.GetFileName(WeaponPath);
            int MarkPosition = WeaponName.IndexOf(" [", StringComparison.Ordinal);
            if (MarkPosition > 0)
            {
                return WeaponName.Substring(0, MarkPosition);
            }

            return WeaponName;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_WeaponFolder);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableWeaponChoice NewUnlockable = new UnlockableWeaponChoice();
            NewUnlockable._ChoiceName = _ChoiceName;
            NewUnlockable._WeaponFolder = _WeaponFolder;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableWeaponChoice NewUnlockable = new UnlockableWeaponChoice();
            NewUnlockable._ChoiceName = BR.ReadString();
            NewUnlockable._WeaponFolder = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Weapon Choice")]
        [Description("Name that displays this choice and saves its selection with the character. It must be unique on the character.")]
        [DefaultValue("")]
        public string ChoiceName
        {
            get
            {
                return _ChoiceName;
            }

            set
            {
                _ChoiceName = value;
            }
        }

        [Category("Weapon Choice")]
        [Description("Folder under Life Sim/Weapons whose weapons are offered, such as Pathfinder 2e/Base - Advanced.")]
        [DefaultValue("")]
        public string WeaponFolder
        {
            get
            {
                return _WeaponFolder;
            }

            set
            {
                _WeaponFolder = value;
            }
        }

        #endregion
    }
}
