using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class AIStrategySetting
    {
        public const byte MinimumValue = 1;

        public static readonly List<AIStrategySetting> ListBattleSummonSetting = new List<AIStrategySetting>()
        {
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.InvasionAggressiveness, "Battle", "Invasion aggressiveness", "Aggressive", "Careful", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.InvasionElement, "Battle", "Choosing the elements of lands to invade", "Anywhere", "Elemental-focused", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.DefenceElement, "Battle", "Choosing the elements of lands to defend", "Anywhere", "Elemental-focused", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.SummonElement, "Summon", "Choosing the elements of lands to summon", "Anywhere", "Elemental-focused", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.CreatureSummonCost, "Summon", "Choosing creatures to summon", "Anything", "Endurance-focused", 9)
        };

        public static readonly List<AIStrategySetting> ListMagicSpellSymbolSetting = new List<AIStrategySetting>()
        {
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.RemainingMagic, "Magic", "Concerned about remaining magic", "Don't worry", "Worry", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.SpellEffectiveness, "Spells", "Concerned about spell effectiveness", "Don't worry", "Worry", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.SpellDamage, "Spells", "Concerned about spell damage", "Don't worry", "Worry", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.CardsInHand, "Spells", "Concerned about cards in hand", "Don't worry", "Worry", 6),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.SpellsOnCepters, "Spells", "Uses spells on enemy players", "Emotional", "Calm", 3),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.Symbols, "Symbols", "Concerned about symbols", "Don't worry", "Worry", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.SymbolChainBuy, "Symbols", "Chain length at which symbols are bought", "Little", "A lot", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.SymbolBuy, "Symbols", "Aggressiveness of symbol buying", "Just a little", "Lots", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.SymbolSell, "Symbols", "Aggressiveness of symbol selling", "Just a little", "Lots", 9)
        };

        public static readonly List<AIStrategySetting> ListCardTerritoryMovementSetting = new List<AIStrategySetting>()
        {
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.CreatureCardsImportance, "Card", "The importance of creature cards", "Unimportant", "Important", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.ItemCardsImportance, "Card", "The importance of item cards", "Unimportant", "Important", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.SpellCardsImportance, "Card", "The importance of spell cards", "Unimportant", "Important", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.LevelingUpLand, "Territory", "Leveling up land", "Just a little", "Lots", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.LandLevelUpCommand, "Territory", "Land Level-Up command usage", "Just a little", "Lots", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.TerrainChangeCommand, "Territory", "Terrain Change command usage", "Sometimes", "All the time", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.CreatureExchangeCommand, "Territory", "Creature Exchange command usage", "Sometimes", "All the time", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.CreatureMovement, "Territory", "Creature Movement command usage", "Sometimes", "All the time", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.CreatureAbility, "Territory", "Creature ability command usage", "Sometimes", "All the time", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.ElementToStopOn, "Movement", "Choosing the elements of lands to stop", "Anywhere", "Element-focused", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.AvoidExpensiveLand, "Movement", "Tendency to avoid expensive land", "Don't worry", "Avoid", 9),
            new AIStrategySetting(PlayerCharacterAIParameters.Settings.PlayerAlliances, "Alliances", "Feelings toward allied players", "Ignore", "Take good care of", 9)
        };

        public readonly PlayerCharacterAIParameters.Settings Setting;
        public readonly string Category;
        public readonly string Label;
        public readonly string LowText;
        public readonly string HighText;
        public readonly byte MaximumValue;

        public AIStrategySetting(PlayerCharacterAIParameters.Settings Setting, string Category, string Label, string LowText, string HighText, byte MaximumValue)
        {
            this.Setting = Setting;
            this.Category = Category;
            this.Label = Label;
            this.LowText = LowText;
            this.HighText = HighText;
            this.MaximumValue = MaximumValue;
        }
    }
}
