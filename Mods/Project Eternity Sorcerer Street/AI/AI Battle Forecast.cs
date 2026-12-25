using System;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIBattleForecast
    {
        private const int SampleCount = 10;
        private const int DamagingHitThreshold = 10;
        public const int ItemSampleCount = SampleCount * 2;

        private readonly SorcererStreetBattleContext Original;
        private readonly BattleCreatureInfo OriginalInvader;
        private readonly BattleCreatureInfo OriginalDefender;
        private readonly int BattleNumber;
        private readonly SpellActivationContext SpellContext;
        private readonly int SpellCost;
        private readonly SorcererStreetBattleContext Battle;
        private readonly SorcererStreetBattleParams Params;
        private readonly Dictionary<Player, Player> DicPlayerCopy;
        private readonly Dictionary<Card, Card> DicCardCopy;
        private bool LastTrialRolledDice;

        public AIBattleForecast(SorcererStreetBattleContext Original, AIBattleSimulation Simulation)
            : this(Original, Original.InvaderCreature, Original.DefenderCreature, Original.BattleNumber, Simulation)
        {
        }

        public AIBattleForecast(SorcererStreetMap Map, TerrainSorcererStreet Destination, int InvaderIndex, CreatureCard Invader = null, SpellActivationContext SpellContext = null, int SpellCost = 0)
            : this(new SorcererStreetBattleContext(), GetCombatant(Map, Map.ListPlayer[InvaderIndex], Invader), GetCombatant(Map, Destination.PlayerOwner, Destination.DefendingCreature), Map.GlobalSorcererStreetBattleContext.BattleNumber + 1, Map.GetAIBattleSimulation())
        {
            Original.SetBattlefield(Map, Destination);
            this.SpellContext = SpellContext;
            this.SpellCost = SpellCost;
        }

        private AIBattleForecast(SorcererStreetBattleContext Original, BattleCreatureInfo Invader, BattleCreatureInfo Defender, int BattleNumber, AIBattleSimulation Simulation)
        {
            Battle = Simulation.Battle;
            Params = Simulation.Params;
            DicPlayerCopy = new Dictionary<Player, Player>();
            DicCardCopy = new Dictionary<Card, Card>();
            this.Original = Original;
            OriginalInvader = Invader;
            OriginalDefender = Defender;
            this.BattleNumber = BattleNumber;
        }

        private static BattleCreatureInfo GetCombatant(SorcererStreetMap Map, Player Owner, CreatureCard Creature)
        {
            return new BattleCreatureInfo(Creature, Owner, Map.DicTeam[Owner.TeamIndex]) { PlayerIndex = Map.ListPlayer.IndexOf(Owner) };
        }

        public List<Card> GetItemChoices(Player Owner, CreatureCard Creature)
        {
            List<Card> ListItemChoice = ActionPanelBattleItemSelectionPhase.GetItemChoices(Owner, Creature, OriginalDefender.Creature, Original);
            if (SpellContext != null && Owner == SpellContext.SpellUser)
            {
                for (int I = ListItemChoice.Count - 1; I > 0; I--)
                {
                    if (Owner.GetFinalCardCost(ListItemChoice[I], null, Original) > Owner.Gold - SpellCost)
                    {
                        ListItemChoice.RemoveAt(I);
                    }
                }
            }
            return ListItemChoice;
        }

        public ItemForecast ChooseItem(List<Card> ListInvaderItem, List<Card> ListDefenderItem, bool ChoosingForInvader)
        {
            return ChooseItem(OriginalInvader, ListInvaderItem, ListDefenderItem, ChoosingForInvader, 0, null);
        }

        public bool IsLandLostWithoutDefenseItemAI(List<Card> ListInvaderItem)
        {
            foreach (Card InvaderItem in ListInvaderItem)
            {
                PlayBattle(OriginalInvader, InvaderItem, null, 0, null);
                if (!DefenderHoldsLand)
                {
                    return true;
                }
            }

            return false;
        }

        public ItemForecast ChooseInvasionItem(CreatureCard Creature, int SummonCost, List<Card> ListSacrifice)
        {
            Player InvadingPlayer = OriginalInvader.Owner;
            List<Card> ListInvaderItem = GetItemChoices(InvadingPlayer, Creature);
            for (int I = ListInvaderItem.Count - 1; I > 0; I--)
            {
                Card InvaderItem = ListInvaderItem[I];
                if (ListSacrifice.Contains(InvaderItem) || InvadingPlayer.GetFinalCardCost(InvaderItem, null, Original) > InvadingPlayer.Gold - SummonCost)
                {
                    ListInvaderItem.RemoveAt(I);
                }
            }
            List<Card> ListDefenderItem = GetItemChoices(OriginalDefender.Owner, OriginalDefender.Creature);
            BattleCreatureInfo Invader = new BattleCreatureInfo(Creature, OriginalInvader.Owner, OriginalInvader.OwnerTeam)
            {
                PlayerIndex = OriginalInvader.PlayerIndex
            };
            return ChooseItem(Invader, ListInvaderItem, ListDefenderItem, true, SummonCost, ListSacrifice);
        }

        private ItemForecast ChooseItem(BattleCreatureInfo Invader, List<Card> ListInvaderItem, List<Card> ListDefenderItem, bool ChoosingForInvader, int SummonCost, List<Card> ListSacrifice)
        {
            Player ItemOwner = Invader.Owner;
            Player Opponent = OriginalDefender.Owner;
            List<Card> ListItemChoice = ListInvaderItem;
            List<Card> ListOpponentItemChoice = ListDefenderItem;
            if (!ChoosingForInvader)
            {
                ItemOwner = OriginalDefender.Owner;
                Opponent = Invader.Owner;
                ListItemChoice = ListDefenderItem;
                ListOpponentItemChoice = ListInvaderItem;
            }

            ItemForecast BestChoice = null;
            foreach (Card ItemChoice in ListItemChoice)
            {
                int ItemCost = GetItemCost(ItemOwner, ItemChoice, Original);
                ItemForecast OpponentPasses = null;
                ItemForecast BestResponse = null;
                int BestResponseCost = 0;
                foreach (Card OpponentItem in ListOpponentItemChoice)
                {
                    Card InvaderItem = ItemChoice;
                    Card DefenderItem = OpponentItem;
                    if (!ChoosingForInvader)
                    {
                        InvaderItem = OpponentItem;
                        DefenderItem = ItemChoice;
                    }

                    ItemForecast Outcome = new ItemForecast(ItemChoice, ItemCost);
                    for (int S = 0; S < SampleCount; S++)
                    {
                        PlaySample(Invader, InvaderItem, DefenderItem, S, SummonCost, ListSacrifice);
                        Outcome.AddTrial(InvaderRemainsOnBoard, DefenderHoldsLand, ChoosingForInvader);
                    }

                    if (OpponentItem == null)
                    {
                        OpponentPasses = Outcome;
                    }

                    int OpponentCost = GetItemCost(Opponent, OpponentItem, Original);
                    if (BestResponse == null || Outcome.OpponentScore > BestResponse.OpponentScore || (Outcome.OpponentScore == BestResponse.OpponentScore && OpponentCost < BestResponseCost))
                    {
                        BestResponse = Outcome;
                        BestResponseCost = OpponentCost;
                    }
                }

                ItemForecast CombinedOutcome = new ItemForecast(ItemChoice, ItemCost);
                CombinedOutcome.AddOutcome(OpponentPasses);
                CombinedOutcome.AddOutcome(BestResponse);
                if (BestChoice == null || CombinedOutcome.Score > BestChoice.Score || (CombinedOutcome.Score == BestChoice.Score && ItemCost < BestChoice.Cost))
                {
                    BestChoice = CombinedOutcome;
                }
            }
            return BestChoice;
        }

        public AIInvasionTrials RunInvasionTrialsAI(CreatureCard Creature, int HandIndex, int SummonCost, List<Card> ListSacrifice)
        {
            Player InvadingPlayer = OriginalInvader.Owner;
            BattleCreatureInfo Invader = new BattleCreatureInfo(Creature, OriginalInvader.Owner, OriginalInvader.OwnerTeam)
            {
                PlayerIndex = OriginalInvader.PlayerIndex
            };

            AIInvasionTrials Trials = new AIInvasionTrials(Creature, HandIndex, SummonCost);
            List<Card> ListDefenderItem = GetItemChoices(OriginalDefender.Owner, OriginalDefender.Creature);
            int DefenderStartingHP = OriginalDefender.Creature.CurrentHP;
            foreach (Card InvaderItem in GetItemChoices(InvadingPlayer, Creature))
            {
                int ItemCost = GetItemCost(InvadingPlayer, InvaderItem, Original);
                if (ListSacrifice.Contains(InvaderItem) || SummonCost + ItemCost > InvadingPlayer.Gold)
                {
                    continue;
                }

                AIInvasionTrialColumn ItemColumn = new AIInvasionTrialColumn(InvaderItem, ItemCost);
                foreach (Card DefenderItem in ListDefenderItem)
                {
                    // One battle with the match dice, so a character that never risks its creature accepts a chance as often as it succeeds.
                    PlayBattle(Invader, InvaderItem, DefenderItem, SummonCost, ListSacrifice);
                    RecordInvasionTrial(Trials, ItemColumn, DefenderStartingHP);
                }

                Trials.ListColumn.Add(ItemColumn);
            }

            Trials.ClearUndamagingStalemates();
            return Trials;
        }

        private void RecordInvasionTrial(AIInvasionTrials Trials, AIInvasionTrialColumn ItemColumn, int DefenderStartingHP)
        {
            if (!DefenderHoldsLand)
            {
                ItemColumn.Wins++;
                Trials.Wins++;
                Trials.GoodOutcomes++;
                return;
            }

            if (InvaderRemainsOnBoard)
            {
                ItemColumn.Stalemates++;
                Trials.Stalemates++;
            }
            else
            {
                ItemColumn.Deaths++;
                Trials.Deaths++;
            }

            if (Battle.DefenderCreature.Creature.CurrentHP + DamagingHitThreshold <= DefenderStartingHP)
            {
                ItemColumn.DamagingTrials++;
                Trials.GoodOutcomes++;
            }
        }

        private static int GetItemCost(Player Owner, Card Item, SorcererStreetBattleContext Battle)
        {
            if (Item == null)
            {
                return 0;
            }
            return Owner.GetFinalCardCost(Item, null, Battle);
        }

        private sealed class TrialDice : Random
        {
            private readonly int TrialCount;
            private int RollRank;
            public bool WasRolled;

            public TrialDice(int Trial, int TrialCount)
            {
                this.TrialCount = TrialCount;
                RollRank = Trial + 1;
            }

            public override int Next(int MaxValue)
            {
                return Convert.ToInt32(Math.Truncate(NextDouble() * MaxValue));
            }

            // Ten trials share each roll evenly: 5 %, 15 % and so on up to 95 %. A 60 % chance then succeeds in exactly 6 trials.
            // Doubling the rank modulo 11 goes through all ten ranks, so each trial gets another one for its next roll.
            public override double NextDouble()
            {
                WasRolled = true;
                RollRank = RollRank * 2 % (TrialCount + 1);
                return (RollRank - 0.5) / TrialCount;
            }
        }

        public sealed class ItemForecast
        {
            public readonly Card Item;
            public readonly int Cost;
            public int Score;
            public int OpponentScore;
            public int Captures;
            public int DefenderLosesLand;
            public int InvaderLeavesBoard;

            public ItemForecast(Card Item, int Cost)
            {
                this.Item = Item;
                this.Cost = Cost;
            }

            public void AddOutcome(ItemForecast Outcome)
            {
                Score += Outcome.Score;
                Captures += Outcome.Captures;
                DefenderLosesLand += Outcome.DefenderLosesLand;
                InvaderLeavesBoard += Outcome.InvaderLeavesBoard;
            }

            public void AddTrial(bool InvaderSurvives, bool DefenderSurvives, bool ChoosingForInvader)
            {
                int InvaderScore = 0;
                int DefenderScore = 0;
                if (!InvaderSurvives)
                {
                    InvaderLeavesBoard++;
                }
                if (!DefenderSurvives)
                {
                    DefenderLosesLand++;
                    if (InvaderSurvives)
                    {
                        Captures++;
                        InvaderScore = 3;
                    }
                }
                else if (InvaderSurvives)
                {
                    InvaderScore = 1;
                    DefenderScore = 2;
                }
                else
                {
                    DefenderScore = 3;
                }

                if (ChoosingForInvader)
                {
                    Score += InvaderScore;
                    OpponentScore += DefenderScore;
                }
                else
                {
                    Score += DefenderScore;
                    OpponentScore += InvaderScore;
                }
            }
        }

        private void PlaySample(BattleCreatureInfo InvaderSource, Card InvaderItem, Card DefenderItem, int Sample, int SummonCost, List<Card> ListSacrifice)
        {
            // Without a roll, every sample ends the same way and the battle still holds the result of the first one.
            if (Sample > 0 && !LastTrialRolledDice)
            {
                return;
            }

            TrialDice Dice = new TrialDice(Sample, SampleCount);
            Random PreviousRandom = RandomHelper.SetThreadRandom(Dice);
            PlayBattle(InvaderSource, InvaderItem, DefenderItem, SummonCost, ListSacrifice);
            RandomHelper.SetThreadRandom(PreviousRandom);
            LastTrialRolledDice = Dice.WasRolled;
        }

        private void PlayBattle(BattleCreatureInfo InvaderSource, Card InvaderItem, Card DefenderItem, int SummonCost, List<Card> ListSacrifice)
        {
            SetUp(InvaderSource, InvaderItem, DefenderItem, SummonCost, ListSacrifice);
            BattleTerrainBonuses.InitializeTerrainBonuses(Battle);
            SimulatedBattlePreparation Preparation = new SimulatedBattlePreparation(Battle);
            while (!Preparation.IsComplete)
            {
                Preparation.StartNextPhase();
                ApplyPendingAbilities();
            }
            PlayAttacks();

            SimulatedBattleResult Result = new SimulatedBattleResult(Battle, null);
            while (!Result.IsComplete)
            {
                Result.AdvanceBattleSequence();
                ApplyPendingAbilities();
            }
        }

        public bool InvaderRemainsOnBoard
        {
            get
            {
                return Battle.InvaderCreature.Creature.CurrentHP > 0 && !Battle.InvaderCreature.DisplacedFromBattle;
            }
        }
        public bool DefenderHoldsLand
        {
            get
            {
                return Battle.DefenderCreature.Creature.CurrentHP > 0 && !Battle.DefenderCreature.DisplacedFromBattle;
            }
        }

        private void ApplyPendingAbilities()
        {
            Battle.AbilitySequence.ApplyPendingAbilities();
            Battle.AbilityPlayback.ClearAnimations();
        }

        private void PlayAttacks()
        {
            BattleAttackSequence Attacks = new BattleAttackSequence(Battle);
            SimulatedBattleAttack NextAttack = Attacks.GetNextAttack();
            while (NextAttack != null)
            {
                while (!NextAttack.IsComplete)
                {
                    NextAttack.StartNextPhase();
                    ApplyPendingAbilities();
                }

                NextAttack = Attacks.GetNextAttack();
            }
        }

        private void SetUp(BattleCreatureInfo InvaderSource, Card InvaderItem, Card DefenderItem, int SummonCost, List<Card> ListSacrifice)
        {
            Battle.Reset();
            DicPlayerCopy.Clear();
            DicCardCopy.Clear();
            Battle.TerrainHolder = new SorcererStreetTerrainHolder();
            Battle.TerrainHolder.ListTerrainType.AddRange(Original.TerrainHolder.ListTerrainType);
            Battle.TotalCreaturesDestroyed = Original.TotalCreaturesDestroyed;
            Battle.CurrentTurn = Original.CurrentTurn;
            Battle.ListSummonedCreature = new List<TerrainSorcererStreet>();
            if (Original.DicCreatureCountByElementType != null)
            {
                Battle.DicCreatureCountByElementType = new Dictionary<CreatureCard.ElementalAffinity, byte>(Original.DicCreatureCountByElementType);
            }

            BattleCreatureInfo Invader = CopyCombatant(InvaderSource);
            BattleCreatureInfo Defender = CopyCombatant(OriginalDefender);
            Battle.ActiveWorldEnchant = CopyWorldEnchant(Original.ActiveWorldEnchant);
            Battle.ActiveWeatherAbility = CopyWeatherAbility(Original.ActiveWeatherAbility);
            foreach (TerrainSorcererStreet Territory in Original.ListSummonedCreature)
            {
                TerrainSorcererStreet Copy = CopyTerritory(Territory);
                Battle.ListSummonedCreature.Add(Copy);
                Copy.PlayerOwner.ListSummonedCreature.Add(Copy);
                if (Original.ListBoostCreatureTerritory.Contains(Territory))
                {
                    Battle.ListBoostCreatureTerritory.Add(Copy);
                }
                if (Territory == Original.BattleTerritory)
                {
                    Battle.SetBattleTerritory(Copy);
                }
            }
            if (Battle.BattleTerritory == null)
            {
                Battle.SetBattleTerritory(CopyTerritory(Original.BattleTerritory));
            }

            CopyPlayerCards(InvaderSource.Owner, Invader.Owner);
            if (OriginalDefender.Owner != InvaderSource.Owner)
            {
                CopyPlayerCards(OriginalDefender.Owner, Defender.Owner);
            }
            if (SpellContext != null)
            {
                Player PayingPlayer = CopyPlayer(SpellContext.SpellUser);
                if (PayingPlayer != Invader.Owner && PayingPlayer != Defender.Owner)
                {
                    CopyPlayerCards(SpellContext.SpellUser, PayingPlayer);
                }
                PayingPlayer.Gold -= SpellCost;
                PayingPlayer.ListCardInHand.Remove(CopyCard(SpellContext.CastingCard));
                if (SpellContext.SelectedCard == InvaderSource.Creature)
                {
                    PayingPlayer.ListCardInHand.Remove(Invader.Creature);
                }
            }
            if (ListSacrifice != null)
            {
                Invader.Owner.Gold -= SummonCost;
                Invader.Owner.ListCardInHand.Remove(Invader.Creature);
                foreach (Card CardToSacrifice in ListSacrifice)
                {
                    Invader.Owner.ListCardInHand.Remove(CopyCard(CardToSacrifice));
                }
            }

            if (Original.InvaderCreature == null)
            {
                Battle.SetBeforeBattle(Invader, Defender, BattleNumber);
            }
            else
            {
                Battle.SetPreparedCombatants(Invader, Defender, BattleNumber);
            }

            Invader.Item = CopyCard(InvaderItem);
            Defender.Item = CopyCard(DefenderItem);
        }

        private BattleCreatureInfo CopyCombatant(BattleCreatureInfo OriginalCombatant)
        {
            Player Owner = CopyPlayer(OriginalCombatant.Owner);
            Team OwnerTeam = new Team(OriginalCombatant.Owner.TeamIndex);
            if (OriginalCombatant.OwnerTeam != null)
            {
                OwnerTeam.Rank = OriginalCombatant.OwnerTeam.Rank;
                OwnerTeam.TotalMagic = OriginalCombatant.OwnerTeam.TotalMagic;
                OwnerTeam.DicCreatureCountByElementType = new Dictionary<byte, byte>(OriginalCombatant.OwnerTeam.DicCreatureCountByElementType);
            }
            OwnerTeam.ListPlayer.Add(Owner);
            return new BattleCreatureInfo(CopyCreature(OriginalCombatant.Creature), Owner, OwnerTeam) { PlayerIndex = OriginalCombatant.PlayerIndex };
        }

        private TerrainSorcererStreet CopyTerritory(TerrainSorcererStreet Territory)
        {
            return new TerrainSorcererStreet(Territory, Territory.GridPosition, Territory.LayerIndex)
            {
                Owner = null,
                PlayerOwner = CopyPlayer(Territory.PlayerOwner),
                DefendingCreature = CopyCreature(Territory.DefendingCreature),
                LandLevel = Territory.LandLevel,
                BaseValue = Territory.BaseValue,
                CurrentValue = Territory.CurrentValue,
                CurrentToll = Territory.CurrentToll,
                TollMultiplier = Territory.TollMultiplier,
                ValueModifier = Territory.ValueModifier
            };
        }

        private Player CopyPlayer(Player Owner)
        {
            if (Owner == null)
            {
                return null;
            }
            if (!DicPlayerCopy.TryGetValue(Owner, out Player Copy))
            {
                Copy = Owner.CopyForBattle();
                DicPlayerCopy.Add(Owner, Copy);
                Copy.Enchant = CopyEnchant(Owner.Enchant);
            }
            return Copy;
        }

        private void CopyPlayerCards(Player Owner, Player Copy)
        {
            foreach (Card HandCard in Owner.ListCardInHand)
            {
                Copy.ListCardInHand.Add(CopyCard(HandCard));
            }

            // Battles count, draw and return book cards without changing them, so every trial shares the cards and only copies the lists.
            Copy.ListCardInDeck.AddRange(Owner.ListCardInDeck);
            Copy.ListRemainingCardInDeck.AddRange(Owner.ListRemainingCardInDeck);
        }

        private CreatureCard CopyCreature(CreatureCard Creature)
        {
            if (Creature == null)
            {
                return null;
            }
            if (!DicCardCopy.TryGetValue(Creature, out Card ExistingCopy))
            {
                CreatureCard Copy = Creature.CopyForBattle();
                DicCardCopy.Add(Creature, Copy);
                CopySkills(Creature, Copy);
                Copy.CopyBattleEnchant(CopyEnchant(Creature.Enchant));
                return Copy;
            }
            return (CreatureCard)ExistingCopy;
        }

        private Card CopyCard(Card SourceCard)
        {
            if (SourceCard == null)
            {
                return null;
            }
            if (SourceCard.CardType == CreatureCard.CreatureCardType)
            {
                return CopyCreature((CreatureCard)SourceCard);
            }
            if (!DicCardCopy.TryGetValue(SourceCard, out Card Copy))
            {
                Copy = SourceCard.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
                DicCardCopy.Add(SourceCard, Copy);
                Copy.ListActiveSkill.Clear();
                CopySkills(SourceCard, Copy);
            }
            return Copy;
        }

        private void CopySkills(Card Source, Card Copy)
        {
            foreach (BaseAutomaticSkill Skill in Source.ListActiveSkill)
            {
                Copy.ListActiveSkill.Add(CopySkill(Skill));
            }
        }

        private BaseAutomaticSkill CopySkill(BaseAutomaticSkill Skill)
        {
            BaseAutomaticSkill Copy = new BaseAutomaticSkill(Skill);
            Copy.ReloadSkills(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget);
            return Copy;
        }

        private WorldEnchant CopyWorldEnchant(WorldEnchant SourceWorldEnchant)
        {
            if (SourceWorldEnchant == null)
            {
                return null;
            }

            return new WorldEnchant(SourceWorldEnchant, CopyEnchant(SourceWorldEnchant.BattleEnchant));
        }

        private WeatherAbility CopyWeatherAbility(WeatherAbility SourceWeatherAbility)
        {
            if (SourceWeatherAbility == null)
            {
                return null;
            }

            List<BaseAutomaticSkill> ListActiveSkillCopy = new List<BaseAutomaticSkill>(SourceWeatherAbility.ListActiveSkill.Count);
            foreach (BaseAutomaticSkill SourceSkill in SourceWeatherAbility.ListActiveSkill)
            {
                ListActiveSkillCopy.Add(CopySkill(SourceSkill));
            }

            return new WeatherAbility(SourceWeatherAbility, ListActiveSkillCopy);
        }

        private Enchant CopyEnchant(Enchant Enchant)
        {
            if (Enchant == null)
            {
                return null;
            }
            return new Enchant(CopySkill(Enchant.Skill)) { SourcePlayer = CopyPlayer(Enchant.SourcePlayer) };
        }
    }
}
