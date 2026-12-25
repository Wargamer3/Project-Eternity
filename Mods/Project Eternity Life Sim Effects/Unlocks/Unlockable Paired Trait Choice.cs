using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one trait among those whose paired trait the character has, as the primary apparition among those it is attuned to. The traits and the ones they are paired
    // with are listed in the same order.
    public sealed class UnlockablePairedTraitChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Paired Trait Choice";

        private string _ChoiceName = "";
        private string _TraitPaths = "";
        private string _NeededTraitPaths = "";
        // The trait selected last, kept so each pass gives the character the same one.
        private Trait GrantedTrait;

        public UnlockablePairedTraitChoice()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter TraitOwner = Params.Owner;
            if (TraitOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                return;
            }

            string[] ArrayTraitPath = _TraitPaths.Split('|', StringSplitOptions.TrimEntries);
            string[] ArrayNeededTraitPath = _NeededTraitPaths.Split('|', StringSplitOptions.TrimEntries);
            LevelUpChoice TraitChoice = new LevelUpChoice(_ChoiceName);
            for (int T = 0; T < ArrayTraitPath.Length; T++)
            {
                if (TraitOwner.HasCreatureTrait(ArrayNeededTraitPath[T]) && !TraitOwner.HasCreatureTrait(ArrayTraitPath[T]))
                {
                    TraitChoice.ListOption.Add(new LevelUpChoiceOption(ArrayTraitPath[T], Path.GetFileName(ArrayTraitPath[T])));
                }
            }

            TraitOwner.OfferLevelUpChoice(TraitChoice);
            string Selection = TraitOwner.GetLevelUpSelection(_ChoiceName);
            if (!TraitChoice.Allows(Selection))
            {
                return;
            }

            if (GrantedTrait == null || GrantedTrait.AssetPath != Selection)
            {
                GrantedTrait = new Trait(Selection);
            }

            TraitOwner.GrantLevelUpTrait(GrantedTrait);
            TraitOwner.RecordAppliedLevelUpChoice(_ChoiceName);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_TraitPaths);
            BW.Write(_NeededTraitPaths);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockablePairedTraitChoice NewUnlockable = new UnlockablePairedTraitChoice();
            NewUnlockable._ChoiceName = _ChoiceName;
            NewUnlockable._TraitPaths = _TraitPaths;
            NewUnlockable._NeededTraitPaths = _NeededTraitPaths;
            return NewUnlockable;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockablePairedTraitChoice NewUnlockable = new UnlockablePairedTraitChoice();
            NewUnlockable._ChoiceName = BR.ReadString();
            NewUnlockable._TraitPaths = BR.ReadString();
            NewUnlockable._NeededTraitPaths = BR.ReadString();
            return NewUnlockable;
        }

        #region Properties

        [Category("Paired Trait Choice")]
        [Description("The name of the choice, as Primary Apparition.")]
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

        [Category("Paired Trait Choice")]
        [Description("Trait paths relative to Life Sim/Traits, without the file extension, separated by |.")]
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
            }
        }

        [Category("Paired Trait Choice")]
        [Description("The trait each of them needs, in the same order, separated by |.")]
        [DefaultValue("")]
        public string NeededTraitPaths
        {
            get
            {
                return _NeededTraitPaths;
            }

            set
            {
                _NeededTraitPaths = value;
            }
        }

        #endregion
    }
}
