using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one of the traits the character has, which gives it a better one, as the relic whose power it deepens. A trait it improved already is not offered.
    public class UnlockableImprovedTraitChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Improved Trait Choice";

        private string _ChoiceName = "";
        private string _OwnedTraitPaths = "";
        private string _OfferedTraitPaths = "";
        private readonly List<Trait> ListOfferedTrait;

        public UnlockableImprovedTraitChoice()
            : base(UnlockableTypeName)
        {
            ListOfferedTrait = new List<Trait>();
        }

        public override void Unlock()
        {
            PlayerCharacter TraitOwner = Params.Owner;
            if (TraitOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                return;
            }

            if (ListOfferedTrait.Count == 0)
            {
                foreach (string TraitPath in _OfferedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    ListOfferedTrait.Add(new Trait(TraitPath));
                }
            }

            LevelUpChoice TraitChoice = new LevelUpChoice(_ChoiceName);
            string Selection = TraitOwner.GetLevelUpSelection(_ChoiceName);
            Trait SelectedTrait = null;
            string[] ArrayOwnedTraitPath = _OwnedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            for (int T = 0; T < ListOfferedTrait.Count; T++)
            {
                Trait OfferedTrait = ListOfferedTrait[T];
                if (!TraitOwner.HasCreatureTrait(ArrayOwnedTraitPath[T]) || TraitOwner.HasCreatureTrait(OfferedTrait.AssetPath))
                {
                    continue;
                }

                TraitChoice.ListOption.Add(new LevelUpChoiceOption(OfferedTrait.AssetPath, OfferedTrait.Name));
                if (OfferedTrait.AssetPath == Selection)
                {
                    SelectedTrait = OfferedTrait;
                }
            }

            TraitOwner.OfferLevelUpChoice(TraitChoice);
            if (SelectedTrait != null)
            {
                TraitOwner.GrantLevelUpTrait(SelectedTrait);
                TraitOwner.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_OwnedTraitPaths);
            BW.Write(_OfferedTraitPaths);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableImprovedTraitChoice NewItem = new UnlockableImprovedTraitChoice();
            NewItem._ChoiceName = _ChoiceName;
            NewItem._OwnedTraitPaths = _OwnedTraitPaths;
            NewItem._OfferedTraitPaths = _OfferedTraitPaths;
            return NewItem;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableImprovedTraitChoice LoadedItem = new UnlockableImprovedTraitChoice();
            LoadedItem._ChoiceName = BR.ReadString();
            LoadedItem._OwnedTraitPaths = BR.ReadString();
            LoadedItem._OfferedTraitPaths = BR.ReadString();
            return LoadedItem;
        }

        #region Properties

        [Category("Improved Trait Choice")]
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

        [Category("Improved Trait Choice")]
        [Description("The traits the character may have, separated by |, each with the one it can improve into at the same place of the offered traits.")]
        [DefaultValue("")]
        public string OwnedTraitPaths
        {
            get
            {
                return _OwnedTraitPaths;
            }

            set
            {
                _OwnedTraitPaths = value;
            }
        }

        [Category("Improved Trait Choice")]
        [Description("The traits offered, separated by |, each only to a character with the trait at the same place of the owned traits.")]
        [DefaultValue("")]
        public string OfferedTraitPaths
        {
            get
            {
                return _OfferedTraitPaths;
            }

            set
            {
                _OfferedTraitPaths = value;
            }
        }

        #endregion
    }
}
