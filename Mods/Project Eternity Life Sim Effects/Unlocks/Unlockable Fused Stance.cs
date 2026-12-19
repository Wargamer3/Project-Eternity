using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Fuse Stance feat: two known stances and a name make one stance that gives the effects of both.
    public class UnlockableFusedStance : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Fused Stance";
        public const string FirstChoiceName = "Fuse Stance - First stance";
        public const string SecondChoiceName = "Fuse Stance - Second stance";
        public const string NameChoiceName = "Fuse Stance - Name";

        private string _CapabilityPath = "";

        public UnlockableFusedStance()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter StanceUser = Params.Owner;
            if (StanceUser.IsLevelUpChoiceApplied(NameChoiceName))
            {
                return;
            }

            List<CharacterCapability> ListKnownStance = FusedStanceRules.GetKnownStances(StanceUser);
            LevelUpChoice FirstChoice = new LevelUpChoice(FirstChoiceName);
            foreach (CharacterCapability FirstStance in ListKnownStance)
            {
                foreach (CharacterCapability SecondStance in ListKnownStance)
                {
                    if (FusedStanceRules.CanCombine(StanceUser, FirstStance, SecondStance))
                    {
                        FirstChoice.ListOption.Add(new LevelUpChoiceOption(FirstStance.RelativePath, FirstStance.Name));
                        break;
                    }
                }
            }

            StanceUser.OfferLevelUpChoice(FirstChoice);
            string FirstSelection = StanceUser.GetLevelUpSelection(FirstChoiceName);
            if (!FirstChoice.Allows(FirstSelection))
            {
                return;
            }

            CharacterCapability FirstComponent = FusedStanceRules.GetStance(ListKnownStance, FirstSelection);
            LevelUpChoice SecondChoice = new LevelUpChoice(SecondChoiceName);
            foreach (CharacterCapability SecondStance in ListKnownStance)
            {
                if (FusedStanceRules.CanCombine(StanceUser, FirstComponent, SecondStance))
                {
                    SecondChoice.ListOption.Add(new LevelUpChoiceOption(SecondStance.RelativePath, SecondStance.Name));
                }
            }

            StanceUser.OfferLevelUpChoice(SecondChoice);
            string SecondSelection = StanceUser.GetLevelUpSelection(SecondChoiceName);
            if (!SecondChoice.Allows(SecondSelection))
            {
                return;
            }

            CharacterCapability SecondComponent = FusedStanceRules.GetStance(ListKnownStance, SecondSelection);
            List<string> ListStanceName = new List<string>();
            foreach (CharacterCapability KnownStance in ListKnownStance)
            {
                ListStanceName.Add(KnownStance.Name);
            }

            LevelUpChoice NameChoice = new LevelUpChoice(NameChoiceName, ListStanceName);
            StanceUser.OfferLevelUpChoice(NameChoice);
            string FusedStanceName = StanceUser.GetLevelUpSelection(NameChoiceName);
            if (!NameChoice.Allows(FusedStanceName))
            {
                return;
            }

            CharacterCapability FusedCapability = new CharacterCapability(_CapabilityPath, null);
            FusedCapability.Name = FusedStanceName;
            for (int A = 0; A < FusedCapability.ListActionEffect.Count; A++)
            {
                if (FusedCapability.ListActionEffect[A].EffectTypeName == FusedStanceEffect.EffectName)
                {
                    FusedCapability.ListActionEffect[A] = new FusedStanceEffect(FirstComponent, SecondComponent,
                        StanceUser.Combat.GetKnownStance(FirstComponent), StanceUser.Combat.GetKnownStance(SecondComponent));
                }
            }

            AddComponentTraits(FusedCapability, FirstComponent);
            AddComponentTraits(FusedCapability, SecondComponent);
            FusedCapability.Init(Params);
            StanceUser.GrantTraitCapability(FusedCapability);
            StanceUser.RecordAppliedLevelUpChoice(NameChoiceName);
        }

        private static void AddComponentTraits(CharacterCapability FusedCapability, CharacterCapability Component)
        {
            foreach (string ComponentTraitPath in Component.ListTraitsRelativePath)
            {
                if (!FusedCapability.ListTraitsRelativePath.Contains(ComponentTraitPath))
                {
                    FusedCapability.ListTraitsRelativePath.Add(ComponentTraitPath);
                }
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_CapabilityPath);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableFusedStance { _CapabilityPath = _CapabilityPath };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableFusedStance { _CapabilityPath = BR.ReadString() };
        }

        #region Properties

        [Category("Stance")]
        [Description("Capability used as the template of the fused stance: its action cost, its traits and its Fused Stance action effect. Path relative to Life Sim/Capabilities, without the file extension.")]
        [DefaultValue("")]
        public string CapabilityPath
        {
            get
            {
                return _CapabilityPath;
            }

            set
            {
                _CapabilityPath = value;
            }
        }

        #endregion
    }
}
