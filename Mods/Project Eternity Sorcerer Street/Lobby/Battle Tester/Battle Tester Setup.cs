using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class BattleTesterSetup
    {
        private const int StartingGold = 100;
        private const int FirstLandTypeIndex = 2;

        public readonly SorcererStreetBattleParams Params;
        public readonly SorcererStreetBattleContext Context;
        public readonly CardBook AllCardsBook;
        public readonly BattleTesterSide Invader;
        public readonly BattleTesterSide Defender;
        public int TerrainHPBonus;
        private readonly ContentManager Content;

        public BattleTesterSetup(CardBook PlayerBook, ContentManager Content)
        {
            this.Content = Content;
            AllCardsBook = CardBook.LoadAllCardsBook();
            Params = new SorcererStreetBattleParams(new SorcererStreetBattleContext());
            Params.ActiveParser = new BattleTesterFormulaParser(Params);

            Context = Params.GlobalContext;
            Context.ListSummonedCreature = new List<TerrainSorcererStreet>();
            Context.DicCreatureCountByElementType = new Dictionary<CreatureCard.ElementalAffinity, byte>();
            Context.CurrentTurn = 1;
            Context.TerrainHolder = new SorcererStreetTerrainHolder();
            Context.TerrainHolder.LoadData();
            Context.SetBattleTerritory(new TerrainSorcererStreet(0, 0, 0, 0, 0, 0, 0));
            Context.BattleTerritory.TerrainTypeIndex = FirstLandTypeIndex;
            TerrainHPBonus = 1;

            Invader = new BattleTesterSide("Invader", Context.SelfCreature, false);
            Defender = new BattleTesterSide("Defender", Context.OpponentCreature, true);
            InitSide(Invader, 0, PlayerBook);
            InitSide(Defender, 1, PlayerBook);

            SetTerritoryCount(CreatureCard.ElementalAffinity.Neutral, Invader, 1);
            SetTerritoryCount(CreatureCard.ElementalAffinity.Fire, Invader, 1);
            SetTerritoryCount(CreatureCard.ElementalAffinity.Water, Invader, 1);
            SetTerritoryCount(CreatureCard.ElementalAffinity.Earth, Invader, 1);
            SetTerritoryCount(CreatureCard.ElementalAffinity.Air, Invader, 1);
        }

        private void InitSide(BattleTesterSide StartingSide, int PlayerIndex, CardBook PlayerBook)
        {
            string PlayerName = StartingSide.SideName + " Player";
            Player SideOwner = new Player(PlayerName, PlayerName, false);
            SideOwner.Gold = StartingGold;
            SideOwner.ListCardInHand.Add(new CreatureCard("Dummy"));
            FillDeck(SideOwner, PlayerBook);

            Team SideTeam = new Team(PlayerIndex + 1);
            SideTeam.Rank = PlayerIndex + 1;
            SideTeam.DicCreatureCountByElementType.Add(Convert.ToByte(CreatureCard.ElementalAffinity.Neutral), 1);
            SideTeam.DicCreatureCountByElementType.Add(Convert.ToByte(CreatureCard.ElementalAffinity.Fire), 1);
            SideTeam.DicCreatureCountByElementType.Add(Convert.ToByte(CreatureCard.ElementalAffinity.Water), 1);
            SideTeam.DicCreatureCountByElementType.Add(Convert.ToByte(CreatureCard.ElementalAffinity.Earth), 1);
            SideTeam.DicCreatureCountByElementType.Add(Convert.ToByte(CreatureCard.ElementalAffinity.Air), 1);

            StartingSide.Combatant.PlayerIndex = PlayerIndex;
            StartingSide.Combatant.Owner = SideOwner;
            StartingSide.Combatant.OwnerTeam = SideTeam;
            StartingSide.SetCreature(CopyFirstCreature());
        }

        private CreatureCard CopyFirstCreature()
        {
            CreatureCard FirstCreature = null;
            foreach (CardInfo AvailableCard in AllCardsBook.ListCard)
            {
                if (FirstCreature == null && AvailableCard.Card.CardType == CreatureCard.CreatureCardType)
                {
                    FirstCreature = CopyCard(AvailableCard.Card) as CreatureCard;
                }
            }

            return FirstCreature;
        }

        private Card CopyCard(Card SourceCard)
        {
            return SourceCard.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
        }

        private void FillDeck(Player SideOwner, CardBook PlayerBook)
        {
            foreach (CardInfo BookCard in PlayerBook.ListCard)
            {
                for (int C = 0; C < BookCard.QuantityOwned; ++C)
                {
                    Card DeckCard = CopyCard(BookCard.Card);
                    DeckCard.LoadMissingCardAssets(Content);
                    SideOwner.ListCardInDeck.Add(DeckCard);
                    SideOwner.ListRemainingCardInDeck.Add(CopyCard(DeckCard));
                }
            }
        }

        public BattleTesterSide GetOpponent(BattleTesterSide ActiveSide)
        {
            if (ActiveSide == Invader)
            {
                return Defender;
            }

            return Invader;
        }

        public int GetTerritoryCount(CreatureCard.ElementalAffinity Element, BattleTesterSide ActiveSide)
        {
            return ActiveSide.Combatant.OwnerTeam.DicCreatureCountByElementType[Convert.ToByte(Element)];
        }

        public void SetTerritoryCount(CreatureCard.ElementalAffinity Element, BattleTesterSide ActiveSide, int TerritoryCount)
        {
            ActiveSide.Combatant.OwnerTeam.DicCreatureCountByElementType[Convert.ToByte(Element)] = Convert.ToByte(TerritoryCount);
            int OpponentTerritoryCount = GetTerritoryCount(Element, GetOpponent(ActiveSide));
            Context.DicCreatureCountByElementType[Element] = Convert.ToByte(TerritoryCount + OpponentTerritoryCount);
        }

        public int GetSummonedCreatureCount(BattleTesterSide ActiveSide)
        {
            int SummonedCreatureCount = 0;
            foreach (TerrainSorcererStreet OccupiedTerritory in Context.ListSummonedCreature)
            {
                if (OccupiedTerritory.PlayerOwner == ActiveSide.Combatant.Owner)
                {
                    ++SummonedCreatureCount;
                }
            }

            return SummonedCreatureCount;
        }

        public void SummonCreature(BattleTesterSide ActiveSide, CreatureCard SummonedCreature)
        {
            TerrainSorcererStreet OccupiedTerritory = new TerrainSorcererStreet(0, 0, 0, 0, 0, 0, 0);
            OccupiedTerritory.TerrainTypeIndex = Context.BattleTerritory.TerrainTypeIndex;
            OccupiedTerritory.DefendingCreature = SummonedCreature;
            OccupiedTerritory.PlayerOwner = ActiveSide.Combatant.Owner;
            Context.ListSummonedCreature.Add(OccupiedTerritory);
        }

        public void RemoveSummonedCreatures(BattleTesterSide ActiveSide)
        {
            for (int C = Context.ListSummonedCreature.Count - 1; C >= 0; --C)
            {
                if (Context.ListSummonedCreature[C].PlayerOwner == ActiveSide.Combatant.Owner)
                {
                    Context.ListSummonedCreature.RemoveAt(C);
                }
            }
        }

        public void CastEnchant(BattleTesterSide EnchantedSide, SpellCard EnchantSpell)
        {
            EnchantedSide.ReturnCardsToBattle();
            GetOpponent(EnchantedSide).ReturnCardsToBattle();
            Context.SpellContext = new SpellActivationContext(EnchantedSide.Combatant.Owner, EnchantSpell);
            ManualSkill CastSpell = EnchantSpell.ListSpell[0];
            for (int E = CastSpell.ListEffect.Count - 1; E >= 0; --E)
            {
                Context.EffectActivationPhase = SorcererStreetBattleContext.EffectActivationPhases.Enchant;
                Context.SetCreatures(EnchantedSide.Combatant, GetOpponent(EnchantedSide).Combatant);
                Params.GlobalPlayerContext.SetPlayer(EnchantedSide.Combatant.PlayerIndex, EnchantedSide.Combatant.Owner);
                CastSpell.ListEffect[E].Copy().ExecuteEffect();
            }

            Context.SpellContext = null;
            EnchantedSide.UpdateEnchantNames(EnchantSpell.Name);
        }

        private void ApplyPlayerEnchant(BattleTesterSide EnchantedSide)
        {
            BattleCreatureInfo EnchantedCombatant = EnchantedSide.Combatant;
            EnchantedCombatant.Owner.ClearAbilities();
            Params.GlobalPlayerContext.SetPlayer(EnchantedCombatant.PlayerIndex, EnchantedCombatant.Owner);
            EnchantHelper.ActivateOnPlayer(Context, EnchantedCombatant.Owner, EnchantedCombatant, GetOpponent(EnchantedSide).Combatant);
        }

        public void PrepareBattle()
        {
            Context.ListActivatedEffect.Clear();
            Invader.ReturnCardsToBattle();
            Defender.ReturnCardsToBattle();
            ApplyPlayerEnchant(Invader);
            ApplyPlayerEnchant(Defender);

            Context.SetBeforeBattle(Invader.Combatant, Defender.Combatant);
            Context.BattleTerritory.DefendingCreature = Defender.Creature;
            Context.BattleTerritory.PlayerOwner = Defender.Combatant.Owner;
            Context.BattleTerritory.LandLevel = TerrainHPBonus;

            Invader.ResetStats();
            Defender.ResetStats();
            Context.InvaderHPBar = Invader.Combatant.FinalHP;
            Context.InvaderSTBar = Invader.Combatant.FinalST;
            Context.DefenderHPBar = Defender.Combatant.FinalHP;
            Context.DefenderSTBar = Defender.Combatant.FinalST;
        }

        public void AddBoardBonuses()
        {
            Defender.Combatant.LandHP = TerrainHPBonus * 10;
            Defender.Combatant.BonusST = Defender.SupportSTBonus * 10;
            Invader.Combatant.BonusST = Invader.SupportSTBonus * 10;
        }

        public void KeepBattleResults()
        {
            Invader.ST = Invader.Creature.CurrentST;
            Defender.ST = Defender.Creature.CurrentST;
            Invader.UpdateEnchantNames(string.Empty);
            Defender.UpdateEnchantNames(string.Empty);
            TerrainHPBonus = Context.BattleTerritory.LandLevel;
        }
    }
}
