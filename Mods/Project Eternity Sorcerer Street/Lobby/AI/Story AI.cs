using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class StoryAI
    {
        private const string StoryAIFolder = "Content/Sorcerer Street/Story AI/";
        private const string StoryAIExtension = ".ini";
        private const string AIHeader = "AI";
        private const string StrategyHeader = "Strategy";
        private const string CardsHeader = "Cards";

        private readonly IniFile IniStoryAI;
        private readonly ItemUnlockConditions UnlockConditions;
        private readonly bool AvailableForSeat;
        private readonly string PlayerName;
        private readonly string BookName;

        public readonly string CharacterPath;

        public StoryAI(string StoryAIPath)
        {
            IniStoryAI = IniFile.ReadFromFile(StoryAIFolder + StoryAIPath + StoryAIExtension);
            UnlockConditions = new ItemUnlockConditions(IniStoryAI.ReadHeader(AIHeader));
            AvailableForSeat = bool.Parse(IniStoryAI.ReadField(AIHeader, "AvailableForSeat"));
            PlayerName = IniStoryAI.ReadField(AIHeader, "Name");
            BookName = IniStoryAI.ReadField(AIHeader, "Book");
            CharacterPath = IniStoryAI.ReadField(AIHeader, "Character");
        }

        public static List<StoryAI> LoadAll()
        {
            string FolderPath = ContentPaths.GetReadPath(StoryAIFolder);
            List<string> ListStoryAIFile = new List<string>(Directory.GetFiles(FolderPath, "*" + StoryAIExtension, SearchOption.AllDirectories));
            ListStoryAIFile.Sort(StringComparer.OrdinalIgnoreCase);

            List<StoryAI> ListStoryAI = new List<StoryAI>(ListStoryAIFile.Count);
            foreach (string StoryAIFile in ListStoryAIFile)
            {
                int StoryAIPathLength = StoryAIFile.Length - FolderPath.Length - StoryAIExtension.Length;
                ListStoryAI.Add(new StoryAI(StoryAIFile.Substring(FolderPath.Length, StoryAIPathLength)));
            }

            return ListStoryAI;
        }

        public bool IsAvailableForSeat(Player AIOwner)
        {
            return AvailableForSeat && SorcererStreetUnlockConditionsEvaluator.IsValid(UnlockConditions, AIOwner);
        }

        public Bot CreateBot(ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            PlayerCharacter BotCharacter = new PlayerCharacter(CharacterPath, Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
            ReadStrategySettings(BotCharacter.PlayerCharacterAIParameter, AIStrategySetting.ListBattleSummonSetting);
            ReadStrategySettings(BotCharacter.PlayerCharacterAIParameter, AIStrategySetting.ListMagicSpellSymbolSetting);
            ReadStrategySettings(BotCharacter.PlayerCharacterAIParameter, AIStrategySetting.ListCardTerritoryMovementSetting);

            CardBook StoryBook = new CardBook(BookName);
            foreach (KeyValuePair<string, string> QuantityByCardPath in IniStoryAI.ReadHeader(CardsHeader))
            {
                Card LoadedCard = Card.LoadCard(QuantityByCardPath.Key, MemoryOptions.GetProfileCardContent(Content), DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                StoryBook.AddCard(new CardInfo(LoadedCard, byte.Parse(QuantityByCardPath.Value)));
            }

            Dictionary<string, CardBook> DicOwnedBook = new Dictionary<string, CardBook>();
            DicOwnedBook.Add(BookName, StoryBook);
            return new Bot(PlayerName, BotCharacter, DicOwnedBook);
        }

        private void ReadStrategySettings(PlayerCharacterAIParameters StoryStrategy, List<AIStrategySetting> ListStrategySetting)
        {
            foreach (AIStrategySetting StrategySetting in ListStrategySetting)
            {
                StoryStrategy.SetSetting(StrategySetting.Setting, byte.Parse(IniStoryAI.ReadField(StrategyHeader, StrategySetting.Setting.ToString())));
            }
        }
    }
}
