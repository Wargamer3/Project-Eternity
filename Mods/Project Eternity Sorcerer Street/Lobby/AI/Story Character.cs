using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class StoryCharacter
    {
        private readonly List<StoryAI> ListAvailableAI;

        public readonly PlayerCharacter Character;

        public StoryCharacter(PlayerCharacter Character)
        {
            this.Character = Character;

            ListAvailableAI = new List<StoryAI>();
        }

        public static List<StoryCharacter> LoadAvailableCharacters(Player AIOwner)
        {
            List<StoryCharacter> ListAvailableCharacter = new List<StoryCharacter>();
            Dictionary<string, StoryCharacter> DicStoryCharacterByPath = new Dictionary<string, StoryCharacter>();
            foreach (StoryAI AvailableAI in StoryAI.LoadAll())
            {
                if (!AvailableAI.IsAvailableForSeat(AIOwner))
                {
                    continue;
                }

                StoryCharacter AICharacter;
                if (!DicStoryCharacterByPath.TryGetValue(AvailableAI.CharacterPath, out AICharacter))
                {
                    AICharacter = new StoryCharacter(new PlayerCharacter(AvailableAI.CharacterPath, GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget, false));
                    DicStoryCharacterByPath.Add(AvailableAI.CharacterPath, AICharacter);
                    ListAvailableCharacter.Add(AICharacter);
                }

                AICharacter.ListAvailableAI.Add(AvailableAI);
            }

            return ListAvailableCharacter;
        }

        public Bot CreateRandomAIBot()
        {
            StoryAI ChosenAI = ListAvailableAI[RandomHelper.Next(ListAvailableAI.Count)];
            return ChosenAI.CreateBot(GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
        }
    }
}
