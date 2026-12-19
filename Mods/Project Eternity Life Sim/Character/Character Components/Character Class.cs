using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class CharacterClass
    {
        public readonly string RelativePath;

        public string Name;
        public string Description;
        public byte BaseHP;
        public readonly List<PlayerCharacter.CharacterStats> ListKeyAttribute;

        public List<Trait> ListTraits;
        public List<string> ListTraitsRelativePath;

        public List<Language> ListLanguage;
        public List<string> ListLanguageRelativePath;

        public Dictionary<string, ProficiencyLink> DicProficiencyLevelByName;

        public List<Unlockable> ListUnlockable;

        public CharacterClass()
        {
            RelativePath = string.Empty;
            ListKeyAttribute = new List<PlayerCharacter.CharacterStats>();

            Name = string.Empty;
            Description = string.Empty;
            BaseHP = 0;

            ListTraits = new List<Trait>(0);
            ListTraitsRelativePath = new List<string>(0);

            ListLanguage = new List<Language>(0);
            ListLanguageRelativePath = new List<string>(0);

            DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>(0);

            ListUnlockable = new List<Unlockable>(0);
        }

        public CharacterClass(string CharacterClassPath, ContentManager Content)
        {
            RelativePath = CharacterClassPath;

            using BinaryReader BR = new BinaryReader(File.OpenRead(ContentPaths.GetReadPath("Content/Life Sim/Classes/" + CharacterClassPath + ".pec")), Encoding.UTF8);

            Name = BR.ReadString();
            Description = BR.ReadString();
            BaseHP = BR.ReadByte();
            byte KeyAttributeCount = BR.ReadByte();
            ListKeyAttribute = new List<PlayerCharacter.CharacterStats>(KeyAttributeCount);
            for (int K = 0; K < KeyAttributeCount; K++)
            {
                if (Enum.TryParse(BR.ReadByte().ToString(), out PlayerCharacter.CharacterStats Attribute))
                {
                    ListKeyAttribute.Add(Attribute);
                }
            }
            
            byte ListTraitsCount = BR.ReadByte();
            ListTraits = new List<Trait>(ListTraitsCount);
            ListTraitsRelativePath = new List<string>(ListTraitsCount);
            for (int T = 0; T < ListTraitsCount; ++T)
            {
                string TraitPath = BR.ReadString();
                ListTraitsRelativePath.Add(TraitPath);
                ListTraits.Add(new Trait(TraitPath));
            }

            byte ListLanguageCount = BR.ReadByte();
            ListLanguage = new List<Language>(ListLanguageCount);
            ListLanguageRelativePath = new List<string>(ListLanguageCount);
            for (int L = 0; L < ListLanguageCount; ++L)
            {
                string LanguagePath = BR.ReadString();
                ListLanguageRelativePath.Add(LanguagePath);
                ListLanguage.Add(new Language(LanguagePath));
            }

            byte ProficienciesCount = BR.ReadByte();
            DicProficiencyLevelByName = new Dictionary<string, ProficiencyLink>(ProficienciesCount);
            for (int P = 0; P < ProficienciesCount; P++)
            {
                ProficiencyLink LoadedProficiencyLink = new ProficiencyLink(BR);
                string ProficiencyPath = LoadedProficiencyLink.LinkedProficiencyRelativePath;
                if (!DicProficiencyLevelByName.TryGetValue(ProficiencyPath, out ProficiencyLink CurrentProficiency) || CurrentProficiency.ProficiencyRank < LoadedProficiencyLink.ProficiencyRank)
                {
                    DicProficiencyLevelByName[ProficiencyPath] = LoadedProficiencyLink;
                }
            }

            byte ListUnlockableCount = BR.ReadByte();
            ListUnlockable = new List<Unlockable>(ListUnlockableCount);
            for (int U = 0; U < ListUnlockableCount; ++U)
            {
                ListUnlockable.Add(new Unlockable(BR));
            }

        }

        // The unlockables are given by PlayerCharacter.ApplyTraitUnlockables, which reads them again after each level and each granted feat.
        public void Init(LifeSimCharacterParams Params)
        {
            foreach (ProficiencyLink ActiveProficiency in DicProficiencyLevelByName.Values)
            {
                ActiveProficiency.ComputeStatBonuses(Params.Owner);
            }
        }
    }
}
