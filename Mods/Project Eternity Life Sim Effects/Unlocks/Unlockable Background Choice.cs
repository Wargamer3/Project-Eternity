using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of another background, of which the character gains only some of the benefits, as its skills and its feat but not its attribute boosts.
    public sealed class UnlockableBackgroundChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Background Choice";

        private string _ChoiceName = "";
        private string _BenefitTypes = "Proficiency|Feat Grant";
        private string _ExcludedTraitPaths = "";
        private string _Folder = "Pathfinder 2e";
        private const string BackgroundFolder = "Content/Life Sim/Character Backgrounds";
        private readonly List<CharacterBackground> ListOfferedBackground;
        // The one the character chose. Null for none yet.
        private CharacterBackground ChosenBackground;

        public UnlockableBackgroundChoice()
            : base(UnlockableTypeName)
        {
            ListOfferedBackground = new List<CharacterBackground>();
        }

        public override void Unlock()
        {
            PlayerCharacter BackgroundOwner = Params.Owner;
            string Selection = BackgroundOwner.GetLevelUpSelection(_ChoiceName);
            if (!BackgroundOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                OfferChoice(BackgroundOwner, Selection);
            }

            if (ChosenBackground == null)
            {
                return;
            }

            foreach (Unlockable Benefit in ChosenBackground.ListUnlockable)
            {
                if (ListHasName(_BenefitTypes, Benefit.ItemToUnlock.UnlcokableTypeName))
                {
                    Benefit.Init(Params, ListSourceStatBoost, DicSourceProficiency);
                    Benefit.CheckUnlocks();
                }
            }
        }

        private void OfferChoice(PlayerCharacter BackgroundOwner, string Selection)
        {
            LevelUpChoice BackgroundChoice = new LevelUpChoice(_ChoiceName);
            if (BackgroundOwner.ListsLevelUpOptions(_ChoiceName))
            {
                ReadBackgrounds();
                foreach (CharacterBackground OfferedBackground in ListOfferedBackground)
                {
                    BackgroundChoice.ListOption.Add(new LevelUpChoiceOption(OfferedBackground.RelativePath, OfferedBackground.Name));
                }
            }

            if (string.IsNullOrEmpty(Selection))
            {
                ChosenBackground = null;
            }
            else if (ChosenBackground == null || ChosenBackground.RelativePath != Selection)
            {
                ChosenBackground = new CharacterBackground(Selection);
            }

            if (ChosenBackground != null && BackgroundChoice.ListOption.Count == 0)
            {
                BackgroundChoice.ListOption.Add(new LevelUpChoiceOption(ChosenBackground.RelativePath, ChosenBackground.Name));
            }

            BackgroundOwner.OfferLevelUpChoice(BackgroundChoice);
            if (ChosenBackground != null)
            {
                BackgroundOwner.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        // Every background of the folder, read once, as the player looks at the choice.
        private void ReadBackgrounds()
        {
            if (ListOfferedBackground.Count > 0)
            {
                return;
            }

            string[] ArrayBackgroundFile = Directory.GetFiles(Path.Combine(BackgroundFolder, _Folder), "*.peb");
            Array.Sort(ArrayBackgroundFile, StringComparer.Ordinal);
            foreach (string BackgroundFile in ArrayBackgroundFile)
            {
                CharacterBackground OfferedBackground = new CharacterBackground(_Folder + "/" + Path.GetFileNameWithoutExtension(BackgroundFile));
                if (!HasExcludedTrait(OfferedBackground))
                {
                    ListOfferedBackground.Add(OfferedBackground);
                }
            }
        }

        private bool HasExcludedTrait(CharacterBackground OfferedBackground)
        {
            foreach (string TraitPath in OfferedBackground.ListTraitsRelativePath)
            {
                if (ListHasName(_ExcludedTraitPaths, TraitPath.Replace('\\', '/')))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ListHasName(string Names, string Name)
        {
            foreach (string ListedName in Names.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (ListedName == Name)
                {
                    return true;
                }
            }

            return false;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_BenefitTypes);
            BW.Write(_ExcludedTraitPaths);
            BW.Write(_Folder);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableBackgroundChoice NewUnlockable = new UnlockableBackgroundChoice();
            NewUnlockable._ChoiceName = _ChoiceName;
            NewUnlockable._BenefitTypes = _BenefitTypes;
            NewUnlockable._ExcludedTraitPaths = _ExcludedTraitPaths;
            NewUnlockable._Folder = _Folder;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableBackgroundChoice NewUnlockable = new UnlockableBackgroundChoice();
            NewUnlockable._ChoiceName = BR.ReadString();
            NewUnlockable._BenefitTypes = BR.ReadString();
            NewUnlockable._ExcludedTraitPaths = BR.ReadString();
            NewUnlockable._Folder = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Background")]
        [Description("Name of the choice.")]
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

        [Category("Background")]
        [Description("The types of the unlockables of the background the character gains, separated by |.")]
        [DefaultValue("Proficiency|Feat Grant")]
        public string BenefitTypes
        {
            get
            {
                return _BenefitTypes;
            }

            set
            {
                _BenefitTypes = value;
            }
        }

        [Category("Background")]
        [Description("Traits separated by |, under Life Sim/Traits. A background with one of them isn't offered, as an uncommon one.")]
        [DefaultValue("")]
        public string ExcludedTraitPaths
        {
            get
            {
                return _ExcludedTraitPaths;
            }

            set
            {
                _ExcludedTraitPaths = value;
            }
        }

        [Category("Background")]
        [Description("The folder of the backgrounds, under Life Sim/Character Backgrounds.")]
        [DefaultValue("Pathfinder 2e")]
        public string Folder
        {
            get
            {
                return _Folder;
            }

            set
            {
                _Folder = value;
            }
        }

        #endregion
    }
}
