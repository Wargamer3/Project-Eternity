using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A trait the character gives one of its companions, such as Mature from the Mature Animal Companion feat. The trait's own unlockables then apply to the companion.
    // With several traits, the character chooses one, such as a specialization, and the choice is saved with the character.
    // The choice can also list master traits the character keeps for itself, such as a familiar's master abilities picked among its familiar abilities.
    // A trait another choice already gave is not offered again, so several choices of familiar abilities give different ones.
    // A repeatable feat can instead give the trait its subject names, such as each specialization of Specialized Companion.
    public class UnlockableCompanionTrait : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Companion Trait";

        private string _CompanionName = "";
        private string _ChoiceName = "";
        private string _TraitPaths = "";
        private string _MasterTraitPaths = "";
        private bool _UsesFeatSubject = false;
        private readonly List<Trait> ListOfferedTrait;
        private readonly List<Trait> ListOfferedMasterTrait;

        public UnlockableCompanionTrait()
            : base(UnlockableTypeName)
        {
            ListOfferedTrait = new List<Trait>();
            ListOfferedMasterTrait = new List<Trait>();
        }

        public override void Unlock()
        {
            PlayerCharacter CompanionMaster = Params.Owner;
            if (_UsesFeatSubject)
            {
                if (Params.UnlockingFeatSubject.Length > 0)
                {
                    CompanionMaster.Companions.GiveCompanionTrait(_CompanionName, Params.UnlockingFeatSubject);
                }

                return;
            }

            string[] ArrayTraitPath = _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            string[] ArrayMasterTraitPath = _MasterTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (ArrayTraitPath.Length == 1 && ArrayMasterTraitPath.Length == 0)
            {
                CompanionMaster.Companions.GiveCompanionTrait(_CompanionName, ArrayTraitPath[0]);
                return;
            }

            if (ListOfferedTrait.Count == 0 && ListOfferedMasterTrait.Count == 0)
            {
                foreach (string TraitPath in ArrayTraitPath)
                {
                    ListOfferedTrait.Add(new Trait(TraitPath));
                }

                foreach (string MasterTraitPath in ArrayMasterTraitPath)
                {
                    ListOfferedMasterTrait.Add(new Trait(MasterTraitPath));
                }
            }

            LevelUpChoice TraitChoice = new LevelUpChoice(_ChoiceName);
            string Selection = CompanionMaster.GetLevelUpSelection(_ChoiceName);
            foreach (Trait OfferedTrait in ListOfferedTrait)
            {
                if (OfferedTrait.AssetPath == Selection)
                {
                    TraitChoice.ListOption.Add(new LevelUpChoiceOption(OfferedTrait.AssetPath, OfferedTrait.Name));
                    CompanionMaster.Companions.GiveCompanionTrait(_CompanionName, OfferedTrait.AssetPath);
                }
                else if (!CompanionMaster.Companions.HasCompanionTrait(_CompanionName, OfferedTrait.AssetPath))
                {
                    TraitChoice.ListOption.Add(new LevelUpChoiceOption(OfferedTrait.AssetPath, OfferedTrait.Name));
                }
            }

            foreach (Trait OfferedMasterTrait in ListOfferedMasterTrait)
            {
                if (OfferedMasterTrait.AssetPath == Selection)
                {
                    TraitChoice.ListOption.Add(new LevelUpChoiceOption(OfferedMasterTrait.AssetPath, OfferedMasterTrait.Name));
                    CompanionMaster.GrantLevelUpTrait(OfferedMasterTrait);
                }
                else if (!CompanionMaster.HasCreatureTrait(OfferedMasterTrait.AssetPath))
                {
                    TraitChoice.ListOption.Add(new LevelUpChoiceOption(OfferedMasterTrait.AssetPath, OfferedMasterTrait.Name));
                }
            }

            CompanionMaster.OfferLevelUpChoice(TraitChoice);
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_CompanionName);
            BW.Write(_ChoiceName);
            BW.Write(_TraitPaths);
            BW.Write(_MasterTraitPaths);
            BW.Write(_UsesFeatSubject);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableCompanionTrait { _CompanionName = _CompanionName, _ChoiceName = _ChoiceName, _TraitPaths = _TraitPaths, _MasterTraitPaths = _MasterTraitPaths, _UsesFeatSubject = _UsesFeatSubject };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableCompanionTrait { _CompanionName = BR.ReadString(), _ChoiceName = BR.ReadString(), _TraitPaths = BR.ReadString(), _MasterTraitPaths = BR.ReadString(), _UsesFeatSubject = BR.ReadBoolean() };
        }

        #region Properties

        [Category("Companion Trait")]
        [Description("Name of the companion that receives the trait, as its Companion unlockable names it.")]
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

        [Category("Companion Trait")]
        [Description("Name that displays the choice and saves its selection with the character when several traits are listed. It must be unique on the character.")]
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

        [Category("Companion Trait")]
        [Description("Paths of the traits relative to Life Sim/Traits, without the file extension, separated by |. One path gives that trait; several offer a choice.")]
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
                ListOfferedMasterTrait.Clear();
            }
        }

        [Category("Companion Trait")]
        [Description("Paths of traits the character keeps for itself when it selects one of them in the same choice, relative to Life Sim/Traits, without the file extension, separated by |.")]
        [DefaultValue("")]
        public string MasterTraitPaths
        {
            get
            {
                return _MasterTraitPaths;
            }

            set
            {
                _MasterTraitPaths = value;
                ListOfferedTrait.Clear();
                ListOfferedMasterTrait.Clear();
            }
        }

        [Category("Companion Trait")]
        [Description("Gives the trait the subject of the feat names, such as a specialization chosen for Specialized Companion, instead of the listed traits.")]
        [DefaultValue(false)]
        public bool UsesFeatSubject
        {
            get
            {
                return _UsesFeatSubject;
            }

            set
            {
                _UsesFeatSubject = value;
            }
        }

        #endregion
    }
}
