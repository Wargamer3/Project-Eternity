using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Scene;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;
using ProjectEternity.GameScreens.BattleMapScreen;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ClosedPlayer : Player
    {
        public override string SaveFileFolder => throw new NotImplementedException();

        public ClosedPlayer()
        {
            Name = "Closed";
            OnlinePlayerType = PlayerTypeNA;
            TeamIndex = -1;
            OnlineClient = new OnlineConnectionDummy();
        }

        public override List<MissionInfo> GetUnlockedMissions()
        {
            throw new NotImplementedException();
        }

        public override void InitFirstTimeInventory()
        {
            throw new NotImplementedException();
        }

        protected override void DoLoadLocally(ContentManager Content, BinaryReader BR)
        {
            throw new NotImplementedException();
        }

        protected override void DoSaveLocally(BinaryWriter BW)
        {
            throw new NotImplementedException();
        }
    }

    public class Player : OnlinePlayerBase
    {

        public SorcererStreetInventory Inventory;
        public SorcererStreetPlayerUnlockInventory UnlockInventory;

        public SorcererStreetUnit GamePiece;
        public int Gold;
        public int CompletedLaps;
        public int TurnRoll;//Sum of the dice rolled this turn, or -1 before the dice are rolled.

        private readonly PlayerAbilities Abilities;//Base abilities that cannot be modified.
        private PlayerAbilities EnchantAbilities;//Based on Abilities

        private PlayerAbilities BattleAbilities;//Based on EnchantAbilities

        public Enchant Enchant;
        public Player LastHostileSpellUser;
        public EffectHolder Effects;

        public List<SorcererStreetMap.Checkpoints> ListPassedCheckpoint;
        public Dictionary<ElementalAffinity, int> DicOwnedSymbols;
        private readonly Dictionary<Area, Dictionary<ElementalAffinity, int>> DicOwnedSymbolCountByArea;
        private readonly Dictionary<Area, Dictionary<ElementalAffinity, int>> DicAnnouncedChainLevelByArea;
        private readonly Dictionary<Area, Dictionary<ElementalAffinity, int>> DicAnnouncedSymbolCountByArea;

        public readonly List<Card> ListCardInDeck;
        public readonly List<Card> ListCardInHand;
        public readonly List<Card> ListRemainingCardInDeck;

        public readonly List<TerrainSorcererStreet> ListSummonedCreature;
        public class PlayerAbilities
        {
            public bool Backward;
            public bool ChooseMovementDirection;
            public int DiceValue;
            public int DiceValueMin;
            public int DiceValueMax;
            public int DiceCount;//Number of dice rolled, the player moves their sum. 0 rolls the normal dice of the match.

            public float ItemCostMultiplier;
            public float SpellCostMultiplier;
            public float CreatureCostMultiplier;
            public bool WaiveCreatureCostBelowHighestInPlay;
            public bool LandLevelLock;

            public bool ItemLimit;//Cannont use Items
            public bool SpellLimit;//Cannont use Spells
            public bool CreatureLimit;//Cannont use Creatures
            public bool InvasionLimit;//Cannot invade.
            public bool CreatureEnchantProtection;//Target Player's territories with Enchantments cannot be targeted by Enchantment spells or Enchantment territory abilities for 8 rounds.
            public bool NeutralizeNextSpell;//Neutralizes the next spell or territory ability that targets target Player (except those that dispel Enchantments).
            public bool TargetProtection;//Target Player cannot be targeted by spells or territory abilities (except those that dispel Enchantments).
            public bool TerritoryTargetProtection;//Target Player's territories cannot be targeted by spells or territory abilities (except those that dispel Enchantments).

            public float TollGainShareMultiplier;//User gains X% of tolls collected by other Players until user reaches the castle.
            public bool Imprisoned;
            public bool SkipsTurns;//The player's turns are skipped while the enchantment lasts.
            public float PaidTollMultiplier;
            public float CollectedTollMultiplier;
            public float CheckpointValueMultiplier;
            public bool TollProtection;//Target Player is exempt from tolls.
            public bool TollLimit;//Target enemy Player cannot claim tolls.
            public int FixedToll;//Toll of every territory of the player, -1 for their usual tolls.

            public float CastleValueMultiplier;//% gold gained by castles
            public bool DrawnCardDiscard;//The card drawn at the start of the turn is discarded.
            public bool IgnoresItemRestrictions;//Creatures can use every type of item.
            public bool IgnoresLandRestrictions;//Creatures can be summoned on every element of land.
            public bool LosesNextSpell;//The next spell the player uses has no effect.
            public bool SpecialTerrainLimit;//Cannot use card shops, temples and fortune tellers.
            public int RewardedRollMinimum;
            public int RewardedRollMaximum;
            public int RollReward;//Gold gained when any player rolls between RewardedRollMinimum and RewardedRollMaximum.
            public bool RewardsOwnRollsOnly;//RollReward is only gained when the player rolls the dice.
            public int CreatureDeathReward;//Gold gained when any creature is destroyed.
            public int SymbolPriceIncrease;//Percentage added to every symbol price.
            public bool AIControlled;//The computer plays for target Player.
            public bool AllowTerrainCommands;//Can use Territory commands on any of his creatures. This is the same effect as landing on a fort or castle.

            public PlayerAbilities()
            {
                Backward = false;
                DiceValue = -1;
                DiceValueMin = -1;
                DiceValueMax = -1;
                DiceCount = 0;

                ItemCostMultiplier = 1;
                SpellCostMultiplier = 1;
                CreatureCostMultiplier = 1;

                CreatureLimit = false;
                InvasionLimit = false;
                CreatureEnchantProtection = false;

                TollGainShareMultiplier = 0;
                PaidTollMultiplier = 1;
                CollectedTollMultiplier = 1;
                CheckpointValueMultiplier = 1;
                TollProtection = false;
                TollLimit = false;
                FixedToll = -1;

                CastleValueMultiplier = 1;
                AllowTerrainCommands = false;
            }

            public PlayerAbilities(PlayerAbilities Other)
            {
                Backward = Other.Backward;
                ChooseMovementDirection = Other.ChooseMovementDirection;
                DiceValue = Other.DiceValue;
                DiceValueMin = Other.DiceValueMin;
                DiceValueMax = Other.DiceValueMax;
                DiceCount = Other.DiceCount;

                ItemCostMultiplier = Other.ItemCostMultiplier;
                SpellCostMultiplier = Other.SpellCostMultiplier;
                CreatureCostMultiplier = Other.CreatureCostMultiplier;
                WaiveCreatureCostBelowHighestInPlay = Other.WaiveCreatureCostBelowHighestInPlay;
                LandLevelLock = Other.LandLevelLock;

                ItemLimit = Other.ItemLimit;
                SpellLimit = Other.SpellLimit;
                NeutralizeNextSpell = Other.NeutralizeNextSpell;
                TargetProtection = Other.TargetProtection;
                TerritoryTargetProtection = Other.TerritoryTargetProtection;
                CreatureLimit = Other.CreatureLimit;
                InvasionLimit = Other.InvasionLimit;
                CreatureEnchantProtection = Other.CreatureEnchantProtection;

                Imprisoned = Other.Imprisoned;
                SkipsTurns = Other.SkipsTurns;
                PaidTollMultiplier = Other.PaidTollMultiplier;
                CollectedTollMultiplier = Other.CollectedTollMultiplier;
                CheckpointValueMultiplier = Other.CheckpointValueMultiplier;
                TollLimit = Other.TollLimit;
                FixedToll = Other.FixedToll;
                TollProtection = Other.TollProtection;
                TollGainShareMultiplier = Other.TollGainShareMultiplier;

                CastleValueMultiplier = Other.CastleValueMultiplier;
                DrawnCardDiscard = Other.DrawnCardDiscard;
                IgnoresItemRestrictions = Other.IgnoresItemRestrictions;
                IgnoresLandRestrictions = Other.IgnoresLandRestrictions;
                LosesNextSpell = Other.LosesNextSpell;
                SpecialTerrainLimit = Other.SpecialTerrainLimit;
                RewardedRollMinimum = Other.RewardedRollMinimum;
                RewardedRollMaximum = Other.RewardedRollMaximum;
                RollReward = Other.RollReward;
                RewardsOwnRollsOnly = Other.RewardsOwnRollsOnly;
                CreatureDeathReward = Other.CreatureDeathReward;
                SymbolPriceIncrease = Other.SymbolPriceIncrease;
                AIControlled = Other.AIControlled;
                AllowTerrainCommands = Other.AllowTerrainCommands;
            }
        }

        public override string SaveFileFolder => "Sorcerer Street/";

        public Player()
        {
            DicOwnedSymbolCountByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            DicAnnouncedChainLevelByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            DicAnnouncedSymbolCountByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            Inventory = new SorcererStreetInventory();
            UnlockInventory = new SorcererStreetPlayerUnlockInventory();
            UnlocksEvaluator = new SorcererStreetUnlockConditionsEvaluator(this);

            ListPassedCheckpoint = new List<SorcererStreetMap.Checkpoints>();
            GamePiece = new SorcererStreetUnit();
            GamePiece.Direction = UnitMapComponent.DirectionNone;
            ListCardInDeck = new List<Card>();
            ListRemainingCardInDeck = new List<Card>(ListCardInDeck);
            ListCardInHand = new List<Card>();
            ListSummonedCreature = new List<TerrainSorcererStreet>();
            Effects = new EffectHolder();

            Abilities = new PlayerAbilities();
            Init();
        }

        public Player(string ID, string Name, bool IsOnline)
            : base(ID, Name, IsOnline)
        {
            DicOwnedSymbolCountByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            DicAnnouncedChainLevelByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            DicAnnouncedSymbolCountByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            Inventory = new SorcererStreetInventory();
            UnlockInventory = new SorcererStreetPlayerUnlockInventory();
            UnlocksEvaluator = new SorcererStreetUnlockConditionsEvaluator(this);

            ListPassedCheckpoint = new List<SorcererStreetMap.Checkpoints>();
            GamePiece = new SorcererStreetUnit();
            GamePiece.Direction = UnitMapComponent.DirectionNone;
            ListCardInDeck = new List<Card>();
            ListRemainingCardInDeck = new List<Card>(ListCardInDeck);
            ListCardInHand = new List<Card>();
            ListSummonedCreature = new List<TerrainSorcererStreet>();
            Effects = new EffectHolder();

            Abilities = new PlayerAbilities();
            Init();
        }

        public Player(string ID, string Name, string OnlinePlayerType, bool IsOnline, int Team, bool IsPlayerControlled, Color Color, List<Card> ListCardInDeck)
            : base(ID, Name, OnlinePlayerType, IsOnline, Team, IsPlayerControlled, Color)
        {
            DicOwnedSymbolCountByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            DicAnnouncedChainLevelByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            DicAnnouncedSymbolCountByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            this.ListCardInDeck = ListCardInDeck;

            Inventory = new SorcererStreetInventory();
            UnlockInventory = new SorcererStreetPlayerUnlockInventory();
            UnlocksEvaluator = new SorcererStreetUnlockConditionsEvaluator(this);

            ListPassedCheckpoint = new List<SorcererStreetMap.Checkpoints>();
            GamePiece = new SorcererStreetUnit();
            GamePiece.Direction = UnitMapComponent.DirectionNone;
            ListRemainingCardInDeck = new List<Card>();
            ListCardInHand = new List<Card>();
            ListSummonedCreature = new List<TerrainSorcererStreet>();
            Effects = new EffectHolder();

            CardBook NewCardBook = new CardBook();
            foreach (Card BookCard in ListCardInDeck)
            {
                NewCardBook.AddCard(new CardInfo(BookCard, 1));
            }

            Inventory.UseBook(NewCardBook);

            Abilities = new PlayerAbilities();
            Init();
        }

        public Player(string ID, string Name, PlayerTypes OnlinePlayerType, bool IsOnline, int Team, bool IsPlayerControlled, Color Color)
            : base(ID, Name, OnlinePlayerType, IsOnline, Team, IsPlayerControlled, Color)
        {
            DicOwnedSymbolCountByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            DicAnnouncedChainLevelByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            DicAnnouncedSymbolCountByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            ListCardInDeck = new List<Card>();
            Inventory = new SorcererStreetInventory();
            UnlockInventory = new SorcererStreetPlayerUnlockInventory();
            UnlocksEvaluator = new SorcererStreetUnlockConditionsEvaluator(this);

            ListPassedCheckpoint = new List<SorcererStreetMap.Checkpoints>();
            GamePiece = new SorcererStreetUnit();
            GamePiece.Direction = UnitMapComponent.DirectionNone;
            ListRemainingCardInDeck = new List<Card>(ListCardInDeck);
            ListCardInHand = new List<Card>();
            ListSummonedCreature = new List<TerrainSorcererStreet>();
            Effects = new EffectHolder();

            Abilities = new PlayerAbilities();
            Init();
        }

        public Player(Player Clone, SorcererStreetBattleParams Params, ContentManager Content)
            : base(Clone)
        {
            DicOwnedSymbolCountByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            DicAnnouncedChainLevelByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            DicAnnouncedSymbolCountByArea = new Dictionary<Area, Dictionary<ElementalAffinity, int>>();
            if (Clone == null)
            {
                return;
            }

            Inventory = Clone.Inventory;
            UnlockInventory = Clone.UnlockInventory;
            UnlocksEvaluator = Clone.UnlocksEvaluator;

            ListCardInDeck = new List<Card>(Clone.Inventory.ActiveBook.ListCard.Count);
            ListPassedCheckpoint = new List<SorcererStreetMap.Checkpoints>();
            GamePiece = Clone.GamePiece;
            GamePiece.Direction = UnitMapComponent.DirectionNone;
            ListRemainingCardInDeck = new List<Card>();
            ListCardInHand = new List<Card>();
            ListSummonedCreature = new List<TerrainSorcererStreet>();
            Effects = new EffectHolder();

            Abilities = new PlayerAbilities();
            Init();
            FillDeck(Params, Content);
            Refill(Params);
        }

        public int GetOwnedSymbols(Area ActiveArea, ElementalAffinity Element)
        {
            if (DicOwnedSymbolCountByArea.TryGetValue(ActiveArea, out Dictionary<ElementalAffinity, int> DicOwnedSymbolCountByElement)
                && DicOwnedSymbolCountByElement.TryGetValue(Element, out int Count))
            {
                return Count;
            }

            return 0;
        }

        public void ChangeOwnedSymbols(Area ActiveArea, ElementalAffinity Element, int Change)
        {
            int Count = checked(GetOwnedSymbols(ActiveArea, Element) + Change);
            int Total = checked(DicOwnedSymbols[Element] + Change);
            if (!DicOwnedSymbolCountByArea.TryGetValue(ActiveArea, out Dictionary<ElementalAffinity, int> DicOwnedSymbolCountByElement))
            {
                DicOwnedSymbolCountByElement = new Dictionary<ElementalAffinity, int>();
                DicOwnedSymbolCountByArea.Add(ActiveArea, DicOwnedSymbolCountByElement);
            }

            DicOwnedSymbolCountByElement[Element] = Count;
            DicOwnedSymbols[Element] = Total;
        }

        public int GetAnnouncedChainLevel(Area ChainArea, ElementalAffinity Element)
        {
            if (DicAnnouncedChainLevelByArea.TryGetValue(ChainArea, out Dictionary<ElementalAffinity, int> DicAnnouncedChainLevelByElement)
                && DicAnnouncedChainLevelByElement.TryGetValue(Element, out int ChainLevel))
            {
                return ChainLevel;
            }

            return 0;
        }

        public void SetAnnouncedChainLevel(Area ChainArea, ElementalAffinity Element, int ChainLevel)
        {
            if (!DicAnnouncedChainLevelByArea.TryGetValue(ChainArea, out Dictionary<ElementalAffinity, int> DicAnnouncedChainLevelByElement))
            {
                DicAnnouncedChainLevelByElement = new Dictionary<ElementalAffinity, int>();
                DicAnnouncedChainLevelByArea.Add(ChainArea, DicAnnouncedChainLevelByElement);
            }

            DicAnnouncedChainLevelByElement[Element] = ChainLevel;
        }

        public int GetAnnouncedOwnedSymbols(Area MarketArea, ElementalAffinity Element)
        {
            if (DicAnnouncedSymbolCountByArea.TryGetValue(MarketArea, out Dictionary<ElementalAffinity, int> DicAnnouncedSymbolCountByElement)
                && DicAnnouncedSymbolCountByElement.TryGetValue(Element, out int Count))
            {
                return Count;
            }

            return 0;
        }

        public void SetAnnouncedOwnedSymbols(Area MarketArea, ElementalAffinity Element, int Count)
        {
            if (!DicAnnouncedSymbolCountByArea.TryGetValue(MarketArea, out Dictionary<ElementalAffinity, int> DicAnnouncedSymbolCountByElement))
            {
                DicAnnouncedSymbolCountByElement = new Dictionary<ElementalAffinity, int>();
                DicAnnouncedSymbolCountByArea.Add(MarketArea, DicAnnouncedSymbolCountByElement);
            }

            DicAnnouncedSymbolCountByElement[Element] = Count;
        }

        public Player CopyForBattle()
        {
            Player Copy = new Player
            {
                Name = Name,
                TeamIndex = TeamIndex,
                IsPlayerControlled = IsPlayerControlled,
                Gold = Gold,
                CompletedLaps = CompletedLaps,
                DicOwnedSymbols = new Dictionary<ElementalAffinity, int>(DicOwnedSymbols)
            };
            Copy.GamePiece.SetPosition(GamePiece.Position);
            if (EnchantAbilities != null)
            {
                Copy.EnchantAbilities = new PlayerAbilities(EnchantAbilities);
            }
            else
            {
                Copy.EnchantAbilities = new PlayerAbilities(Abilities);
            }
            if (BattleAbilities != null)
            {
                Copy.BattleAbilities = new PlayerAbilities(BattleAbilities);
            }
            else
            {
                Copy.BattleAbilities = new PlayerAbilities(Abilities);
            }
            return Copy;
        }

        private void Init()
        {
            EnchantAbilities = new PlayerAbilities();
            BattleAbilities = new PlayerAbilities();

            DicOwnedSymbols = new Dictionary<ElementalAffinity, int>();
            DicOwnedSymbols.Add(ElementalAffinity.Air, 0);
            DicOwnedSymbols.Add(ElementalAffinity.Earth, 0);
            DicOwnedSymbols.Add(ElementalAffinity.Fire, 0);
            DicOwnedSymbols.Add(ElementalAffinity.Water, 0);
            DicOwnedSymbols.Add(ElementalAffinity.Neutral, 0);
        }

        protected override void DoLoadLocally(ContentManager Content, BinaryReader BR)
        {
            Inventory.Load(BR, Content, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
            AddDefaultCharacters(Content, false);
            if (SorcererStreetPlayerUnlockInventory.GlobalBook == null)
            {
                SorcererStreetPlayerUnlockInventory.GlobalBook = Inventory.GlobalBook;
            }

            UnlockInventory.LoadPlayerUnlocks(Name);
        }

        public void LoadOnlineInventory(byte[] ArrayPackedInventory, ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect, Dictionary<string,
            AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            BinaryReader ProfileReader;
            BinaryReader UnlockReader;
            OpenPackedInventory(ArrayPackedInventory, out ProfileReader, out UnlockReader);
            Inventory.Load(ProfileReader, Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
            UnlockInventory.ReadUnlocks(UnlockReader);
            UnlockInventory.HasFinishedReadingPlayerShopItems = true;
            ProfileReader.Close();
            UnlockReader.Close();
        }

        private void AddDefaultCharacters(ContentManager Content, bool IsNewProfile)
        {
            IniFile DefaultCharacters = IniFile.ReadFromFile("Content/Sorcerer Street Lobby Default Characters.ini");
            foreach (string CharacterName in DefaultCharacters.ReadAllKeys())
            {
                Dictionary<string, string> CharacterSettings = DefaultCharacters.ReadHeader(CharacterName);
                string CharacterPath = CharacterSettings["Path"];
                if (Inventory.DicOwnedCharacter.ContainsKey(CharacterPath))
                {
                    continue;
                }

                string AddToExistingProfiles;
                if (!IsNewProfile && (!CharacterSettings.TryGetValue("AddToExistingProfiles", out AddToExistingProfiles) || !bool.Parse(AddToExistingProfiles)))
                {
                    continue;
                }

                bool SelectCharacter = IsNewProfile && Inventory.Character == null;
                PlayerCharacterInfo DefaultCharacter = new PlayerCharacterInfo(new PlayerCharacter(CharacterPath, Content, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget, SelectCharacter));
                Inventory.DicOwnedCharacter.Add(CharacterPath, DefaultCharacter);
                Inventory.AddCharacter(DefaultCharacter);
                if (SelectCharacter)
                {
                    Inventory.Character = DefaultCharacter;
                }
            }
        }

        public override void InitFirstTimeInventory()
        {
            List<string> ListStarterBookName = StarterBook.GetNames();
            StarterBook FirstStarterBook = new StarterBook(ListStarterBookName[RandomHelper.Next(ListStarterBookName.Count)]);
            CardBook FirstBook = FirstStarterBook.CreateBook(FirstStarterBook.Name);

            foreach (CardInfo StarterCard in FirstStarterBook.ListCard)
            {
                Inventory.GlobalBook.AddCard(StarterCard);
            }

            Inventory.ActiveBook = FirstBook;
            Inventory.AddBook(FirstBook);

            AddDefaultCharacters(GameScreen.ContentFallback, true);

            IniFile IniDefaultMissions = IniFile.ReadFromFile("Content/Sorcerer Street Lobby Default Missions.ini");

            foreach (string ActiveKey in IniDefaultMissions.ReadAllKeys())
            {
                string MissionPath = IniDefaultMissions.ReadField(ActiveKey, "Path");
                Inventory.DicOwnedMission.Add(MissionPath, new MissionInfo(MissionPath, 0));
            }

            InitFirstTimeBot();

            if (SorcererStreetPlayerUnlockInventory.GlobalBook == null)
            {
                SorcererStreetPlayerUnlockInventory.GlobalBook = Inventory.GlobalBook;
            }

            UnlockInventory.HasFinishedReadingPlayerShopItems = true;
        }

        private void InitFirstTimeBot()
        {
            IniFileReader GlobalUnlockIniAsync = new IniFileReader("Content/Sorcerer Street Lobby Default Bots.ini");

            Dictionary<string, List<Tuple<string, string>>> DicContentByHeader = GlobalUnlockIniAsync.ReadAllContent();

            foreach (string BotName in DicContentByHeader.Keys)
            {
                int BookNumber = 1;
                string CharacterName = null;
                CardBook ActiveBook = null;
                CardInfo ActiveCard = null;
                Dictionary<string, CardBook> DicOwnedBook = new Dictionary<string, CardBook>();

                foreach (Tuple<string, string> ActiveHeaderValues in DicContentByHeader[BotName])
                {
                    if (ActiveHeaderValues.Item1 == "Character")
                    {
                        CharacterName = ActiveHeaderValues.Item2;
                    }
                    else
                    if (ActiveHeaderValues.Item1 == "Book" + BookNumber)
                    {
                        ActiveBook = new CardBook(ActiveHeaderValues.Item2);
                        ActiveBook.LastModification = DateTime.Now;
                        BookNumber++;
                        DicOwnedBook.Add(ActiveHeaderValues.Item2, ActiveBook);
                    }
                    else if (ActiveHeaderValues.Item1 == "Card")
                    {
                        ActiveCard = new CardInfo(Card.LoadCard(ActiveHeaderValues.Item2, MemoryOptions.GetProfileCardContent(GameScreen.ContentFallback), PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget), 0);
                        ActiveBook.AddCard(ActiveCard);
                    }
                    else if (ActiveHeaderValues.Item1 == "Quantity")
                    {
                        ActiveCard.QuantityOwned = byte.Parse(ActiveHeaderValues.Item2);
                    }
                }

                Inventory.AddBot(new Bot(BotName, new PlayerCharacter(CharacterName, GameScreen.ContentFallback, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget), DicOwnedBook));
            }
        }

        protected override void DoSaveLocally(BinaryWriter BW)
        {
            Inventory.Save(BW);
            UnlockInventory.SaveLocally(Name);
        }

        // The other answers of the scene come from an earlier time the player saw it, so they are forgotten.
        public void RememberStoryAnswers(List<SceneAnswer> ListSceneAnswer, List<string> ListGivenAnswerName)
        {
            if (!IsPlayerControlled)
            {
                return;
            }

            bool AnswersChanged = false;
            foreach (SceneAnswer EarlierAnswer in ListSceneAnswer)
            {
                if (!ListGivenAnswerName.Contains(EarlierAnswer.Name))
                {
                    AnswersChanged |= Inventory.ListStoryAnswer.Remove(EarlierAnswer.Name);
                }
            }

            foreach (string GivenAnswerName in ListGivenAnswerName)
            {
                if (GivenAnswerName.Length > 0 && !Inventory.ListStoryAnswer.Contains(GivenAnswerName))
                {
                    Inventory.ListStoryAnswer.Add(GivenAnswerName);
                    AnswersChanged = true;
                }
            }

            if (AnswersChanged)
            {
                SaveLocally();
            }
        }

        public void UseBot(Bot SelectedBot)
        {
            Name = SelectedBot.Name;
            Inventory.Character = new PlayerCharacterInfo(new PlayerCharacter(SelectedBot.Character));
            Inventory.ActiveBook = new CardBook(SelectedBot.ActiveBook, SelectedBot.ActiveBook.BookName, PlayerManager.DicRequirement, PlayerManager.DicEffect, PlayerManager.DicAutomaticSkillTarget, PlayerManager.DicManualSkillTarget);
        }

        /// <summary>
        /// Takes a copy of every card of the active book. The cards of a profile usually have no illustration, so the match loads the ones it plays with.
        /// </summary>
        public void FillDeck(SorcererStreetBattleParams Params, ContentManager Content)
        {
            ListCardInDeck.Clear();
            for (int C = 0; C < Inventory.ActiveBook.ListCard.Count; C++)
            {
                for (int Q = 0; Q < Inventory.ActiveBook.ListCard[C].QuantityOwned; ++Q)
                {
                    Card DeckCard = Inventory.ActiveBook.ListCard[C].Card.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                    if (Content != null)
                    {
                        DeckCard.LoadMissingCardAssets(Content);
                    }

                    ListCardInDeck.Add(DeckCard);
                }
            }
        }

        public void Refill(SorcererStreetBattleParams Params)
        {
            ListRemainingCardInDeck.Clear();
            foreach (Card BookCard in ListCardInDeck)
            {
                ListRemainingCardInDeck.Add(BookCard.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
            }

            int RemainingCardToShuffleCount = ListRemainingCardInDeck.Count;
            while (RemainingCardToShuffleCount-- > 1)
            {
                int ShuffleIndex = RandomHelper.Next(RemainingCardToShuffleCount + 1);
                Card ActiveCard = ListRemainingCardInDeck[ShuffleIndex];
                ListRemainingCardInDeck[ShuffleIndex] = ListRemainingCardInDeck[RemainingCardToShuffleCount];
                ListRemainingCardInDeck[RemainingCardToShuffleCount] = ActiveCard;
            }
        }

        public Card DrawCard(SorcererStreetBattleParams Params)
        {
            if (ListRemainingCardInDeck.Count == 0)
            {
                Refill(Params);
            }

            Card DrawnCard = ListRemainingCardInDeck[0];
            ListRemainingCardInDeck.RemoveAt(0);
            ListCardInHand.Add(DrawnCard);
            return DrawnCard;
        }

        public void DrawCards(SorcererStreetBattleParams Params, int Count)
        {
            for (int I = 0; I < Count; I++)
            {
                DrawCard(Params);
            }
        }

        public void ClearAbilities()
        {
            EnchantAbilities = null;
            BattleAbilities = null;
        }

        public bool IsAIControlled()
        {
            return !IsPlayerControlled || GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).AIControlled;
        }

        public int GetLocalControllerIndex()
        {
            if (!IsPlayerControlled || IsOnline)
            {
                return -1;
            }
            if (GameplayType >= GameplayTypes.Controller1 && GameplayType <= GameplayTypes.Controller4)
            {
                return Convert.ToInt32(GameplayType) - Convert.ToInt32(GameplayTypes.Controller1);
            }
#if WINDOWS_UAP
            return 0;
#else
            return -1;
#endif
        }

        public PlayerAbilities GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases EffectActivationPhase)
        {
            if (EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Enchant)
            {
                if (EnchantAbilities == null)
                {
                    EnchantAbilities = new PlayerAbilities(Abilities);
                }
                return EnchantAbilities;
            }
            else if (EffectActivationPhase == SorcererStreetBattleContext.EffectActivationPhases.Battle)
            {
                if (BattleAbilities == null)
                {
                    BattleAbilities = new PlayerAbilities(Abilities);
                }
                return BattleAbilities;
            }

            return Abilities;
        }

        public int GetFinalCardCost(Card SelectedCard, SorcererStreetMap Map = null, SorcererStreetBattleContext Battle = null)
        {
            int TotalCost = SelectedCard.MagicCost;
            switch (SelectedCard.CardType)
            {
                case CreatureCardType:
                    if (Map != null && GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).WaiveCreatureCostBelowHighestInPlay
                        && Map.ListSummonedCreature.Any(Terrain => Terrain.DefendingCreature != null && Terrain.DefendingCreature.MagicCost > SelectedCard.MagicCost))
                    {
                        return 0;
                    }

                    TotalCost = (int)(TotalCost * GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).CreatureCostMultiplier);
                    break;

                case SpellCard.SpellCardType:
                    TotalCost = (int)(TotalCost * GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).SpellCostMultiplier);
                    break;

                case ItemCard.ItemCardType:
                    TotalCost = (int)(TotalCost * GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).ItemCostMultiplier);
                    break;
            }

            if (ReadBoardGlobals(Map, Battle).IncreaseRareCardCosts)
            {
                if (SelectedCard.Rarity == Card.CardRarities.Strange)
                {
                    TotalCost = checked(TotalCost * 3 / 2);
                }
                else if (SelectedCard.Rarity == Card.CardRarities.Rare || SelectedCard.Rarity == Card.CardRarities.Extra)
                {
                    TotalCost = checked(TotalCost * 2);
                }
            }

            return TotalCost;
        }

        private static GlobalCreatureAbilities ReadBoardGlobals(SorcererStreetMap Map, SorcererStreetBattleContext Battle)
        {
            if (Battle != null)
            {
                return Battle.GetGlobalAbilities();
            }
            if (Map != null)
            {
                return Map.GetGlobalCreatureAbilities();
            }
            return new GlobalCreatureAbilities();
        }

        public CreatureCard GetCreatureInHand(int HandIndex)
        {
            if (ListCardInHand[HandIndex] is CreatureCard Creature)
            {
                return Creature;
            }
            return null;
        }

        public SpellCard GetSpellInHand(int HandIndex)
        {
            if (ListCardInHand[HandIndex] is SpellCard Spell)
            {
                return Spell;
            }
            return null;
        }

        public CreatureCard GetCreatureInDeck(int DeckIndex)
        {
            if (ListCardInDeck[DeckIndex] is CreatureCard Creature)
            {
                return Creature;
            }
            return null;
        }

        /// <summary>
        /// The creature that will be drawn after UpcomingIndex other cards, or null if that card is something else.
        /// </summary>
        public CreatureCard GetUpcomingCreature(int UpcomingIndex)
        {
            if (ListRemainingCardInDeck[UpcomingIndex] is CreatureCard Creature)
            {
                return Creature;
            }
            return null;
        }

        public ItemCard GetItemInHand(int HandIndex)
        {
            if (ListCardInHand[HandIndex] is ItemCard Item)
            {
                return Item;
            }
            return null;
        }

        private bool IsItemRestricted(CreatureCard Creature, Card Item)
        {
            if (Item.CardType == ItemCard.ItemCardType && GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).IgnoresItemRestrictions)
            {
                return false;
            }

            return Item.IsEquipmentRestricted(Creature);
        }

        public bool CanEquipBattleItem(CreatureCard Creature, Card Item, SorcererStreetMap Map)
        {
            return !IsItemRestricted(Creature, Item) && CanUseCard(Item, Map);
        }

        public bool CanEquipBattleItem(CreatureCard Creature, Card Item, CreatureCard Defender, SorcererStreetBattleContext Battle)
        {
            return CanEquipBattleItem(Creature, Item, Defender, Battle, out _);
        }

        public bool CanEquipBattleItem(CreatureCard Creature, Card Item, CreatureCard Defender, SorcererStreetBattleContext Battle, out bool InsufficientGold)
        {
            InsufficientGold = false;
            if (IsItemRestricted(Creature, Item) || Defender.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).BattleItemLimit)
            {
                return false;
            }
            return CanUseCard(Item, null, Battle, out InsufficientGold);
        }

        public int GetHandCardCount(string CardType)
        {
            int HandCardCount = 0;
            foreach (Card HandCard in ListCardInHand)
            {
                if (HandCard.CardType == CardType)
                {
                    HandCardCount++;
                }
            }

            return HandCardCount;
        }

        public bool CanUseCard(Card SelectedCard, SorcererStreetMap Map = null, SorcererStreetBattleContext Battle = null)
        {
            return CanUseCard(SelectedCard, Map, Battle, out _, out _);
        }

        public bool CanUseCard(Card SelectedCard, SorcererStreetMap Map, SorcererStreetBattleContext Battle, out bool InsufficientGold)
        {
            return CanUseCard(SelectedCard, Map, Battle, out _, out InsufficientGold);
        }

        public bool CanUseCard(Card SelectedCard, SorcererStreetMap Map, SorcererStreetBattleContext Battle, out SpellCard HandSpell, out bool InsufficientGold)
        {
            HandSpell = null;
            InsufficientGold = false;
            switch (SelectedCard.CardType)
            {
                case CreatureCardType:
                    if (GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).CreatureLimit)
                    {
                        return false;
                    }
                    break;

                case SpellCard.SpellCardType:
                    if (GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).SpellLimit)
                    {
                        return false;
                    }
                    if (SelectedCard is SpellCard Spell)
                    {
                        HandSpell = Spell;
                        if (ListCardInHand.Count - 1 < Spell.DiscardCost || Map != null && !Spell.CanActivateOnMap(Map, this))
                        {
                            return false;
                        }
                    }
                    break;

                case ItemCard.ItemCardType:
                    if (GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).ItemLimit)
                    {
                        return false;
                    }
                    break;
            }

            InsufficientGold = IsCardSelectionBlockedByInsufficientGold(SelectedCard, Map, Battle);
            return !InsufficientGold;
        }

        private bool IsCardSelectionBlockedByInsufficientGold(Card SelectedCard, SorcererStreetMap Map, SorcererStreetBattleContext Battle)
        {
            return Gold < GetFinalCardCost(SelectedCard, Map, Battle);
        }

        public override List<MissionInfo> GetUnlockedMissions()
        {
            return new List<MissionInfo>(Inventory.DicOwnedMission.Values);
        }
    }
}
