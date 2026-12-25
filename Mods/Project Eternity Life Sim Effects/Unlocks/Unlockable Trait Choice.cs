using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one trait among a short list written on the feat or trait itself, such as the spell a feat lets the character learn.
    // A trait the character already has is not offered, so the second apparition or ikon of a class is another one.
    public class UnlockableTraitChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Trait Choice";

        private string _ChoiceName = "";
        private string _TraitPaths = "";
        private readonly List<Trait> ListOfferedTrait;

        public UnlockableTraitChoice()
            : base(UnlockableTypeName)
        {
            ListOfferedTrait = new List<Trait>();
        }

        public override void Unlock()
        {
            PlayerCharacter TraitOwner = Params.Owner;
            if (ListOfferedTrait.Count == 0)
            {
                foreach (string TraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    ListOfferedTrait.Add(new Trait(TraitPath));
                }
            }

            LevelUpChoice TraitChoice = new LevelUpChoice(_ChoiceName);
            string Selection = TraitOwner.GetLevelUpSelection(_ChoiceName);
            Trait SelectedTrait = null;
            foreach (Trait OfferedTrait in ListOfferedTrait)
            {
                if (TraitOwner.HasCreatureTrait(OfferedTrait.AssetPath))
                {
                    continue;
                }

                TraitChoice.ListOption.Add(new LevelUpChoiceOption(OfferedTrait.AssetPath, OfferedTrait.Name));
                if (OfferedTrait.AssetPath == Selection)
                {
                    SelectedTrait = OfferedTrait;
                }
            }

            if (TraitOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                TraitOwner.AddLevelUpOptions(TraitChoice);
                return;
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
            BW.Write(_TraitPaths);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableTraitChoice { _ChoiceName = _ChoiceName, _TraitPaths = _TraitPaths };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableTraitChoice { _ChoiceName = BR.ReadString(), _TraitPaths = BR.ReadString() };
        }

        #region Properties

        [Category("Trait Choice")]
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

        [Category("Trait Choice")]
        [Description("Paths of the offered traits relative to Life Sim/Traits, without the file extension, separated by |.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }

            set
            {
                _TraitPaths = value;
                ListOfferedTrait.Clear();
            }
        }

        #endregion
    }
}
