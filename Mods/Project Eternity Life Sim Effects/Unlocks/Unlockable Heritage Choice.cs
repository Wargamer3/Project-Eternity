using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of another heritage, whose benefits the character gains besides its own, as one that awakens late. One it already has isn't offered.
    public sealed class UnlockableHeritageChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Heritage Choice";

        private string _ChoiceName = "";
        private string _HeritagePaths = "";
        private readonly List<CharacterHeritage> ListOfferedHeritage;

        public UnlockableHeritageChoice()
            : base(UnlockableTypeName)
        {
            ListOfferedHeritage = new List<CharacterHeritage>();
        }

        public override void Unlock()
        {
            PlayerCharacter Heir = Params.Owner;
            if (ListOfferedHeritage.Count == 0)
            {
                foreach (string HeritagePath in _HeritagePaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    ListOfferedHeritage.Add(new CharacterHeritage(HeritagePath));
                }
            }

            if (Heir.IsLevelUpChoiceApplied(_ChoiceName))
            {
                return;
            }

            LevelUpChoice HeritageChoice = new LevelUpChoice(_ChoiceName);
            string Selection = Heir.GetLevelUpSelection(_ChoiceName);
            CharacterHeritage SelectedHeritage = null;
            foreach (CharacterHeritage OfferedHeritage in ListOfferedHeritage)
            {
                if (Heir.HasHeritage(OfferedHeritage.RelativePath))
                {
                    continue;
                }

                HeritageChoice.ListOption.Add(new LevelUpChoiceOption(OfferedHeritage.RelativePath, OfferedHeritage.Name));
                if (OfferedHeritage.RelativePath == Selection)
                {
                    SelectedHeritage = OfferedHeritage;
                }
            }

            Heir.OfferLevelUpChoice(HeritageChoice);
            if (SelectedHeritage != null)
            {
                Heir.GrantHeritage(SelectedHeritage);
                Heir.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_HeritagePaths);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableHeritageChoice NewUnlockable = new UnlockableHeritageChoice();
            NewUnlockable._ChoiceName = _ChoiceName;
            NewUnlockable._HeritagePaths = _HeritagePaths;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableHeritageChoice NewUnlockable = new UnlockableHeritageChoice();
            NewUnlockable._ChoiceName = BR.ReadString();
            NewUnlockable._HeritagePaths = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Choice")]
        [Description("The name of the choice, unique on the character.")]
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

        [Category("Choice")]
        [Description("Paths of the offered heritages relative to Life Sim/Heritages, without the file extension, separated by |.")]
        [DefaultValue("")]
        public string HeritagePaths
        {
            get
            {
                return _HeritagePaths;
            }

            set
            {
                _HeritagePaths = value;
            }
        }

        #endregion
    }
}
