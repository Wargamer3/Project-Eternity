using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class SorcererStreetFormulaParser : FormulaParser
    {
        protected SorcererStreetBattleParams Params;
        private readonly SpellActivationContext ForecastSpellContext;
        private readonly int SpellUserGold;
        private readonly int TargetGold;
        private readonly int CardsPaid;

        public SorcererStreetFormulaParser(SorcererStreetBattleParams Params)
        {
            this.Params = Params;
        }

        public SorcererStreetFormulaParser(SorcererStreetBattleParams Params, SpellActivationContext ForecastSpellContext, int SpellUserGold, int TargetGold, int CardsPaid)
            : this(Params)
        {
            this.ForecastSpellContext = ForecastSpellContext;
            this.SpellUserGold = SpellUserGold;
            this.TargetGold = TargetGold;
            this.CardsPaid = CardsPaid;
        }

        private Team GetOwnerTeam(Player Owner)
        {
            if (Params.Map != null)
            {
                return Params.Map.DicTeam[Owner.TeamIndex];
            }

            //A simulated battle has no map, its combatants carry their teams.
            SorcererStreetBattleContext Battle = Params.GlobalContext;
            if (Battle.SelfCreature.Owner == Owner)
            {
                return Battle.SelfCreature.OwnerTeam;
            }

            return Battle.OpponentCreature.OwnerTeam;
        }

        private int CountTerritories(Player Owner, string Element)
        {
            int TerrainIndex = Params.GlobalContext.TerrainHolder.ListTerrainType.IndexOf(Element);
            if (TerrainIndex >= 0 && GetOwnerTeam(Owner).DicCreatureCountByElementType.TryGetValue(Convert.ToByte(TerrainIndex), out byte Count))
            {
                return Count;
            }
            return 0;
        }

        protected override string ValueFromVariable(string Input)
        {
            Input = Input.Trim(' ');

            string[] ArrayExpressionPart = Input.Split('.');
            string ReturnExpression = null;
            if (ArrayExpressionPart.Length >= 3)
            {
                List<Player> ListPlayer = new List<Player>();
                if (ArrayExpressionPart[0] == "player")
                {
                    int PlayerIndex = Convert.ToInt32(ArrayExpressionPart[1]) - 1;
                    if (PlayerIndex < Params.Map.ListPlayer.Count)
                    {
                        ListPlayer.Add(Params.Map.ListPlayer[PlayerIndex]);
                    }

                    string[] ArrayPlayerExpressionPart = new string[ArrayExpressionPart.Length - 2];
                    Array.Copy(ArrayExpressionPart, 2, ArrayPlayerExpressionPart, 0, ArrayPlayerExpressionPart.Length);
                    ArrayExpressionPart = ArrayPlayerExpressionPart;
                }

                switch (ArrayExpressionPart[0])
                {
                    case "unit":
                        ReturnExpression = CreatureValueFromVariable(ListPlayer, ArrayExpressionPart);
                        break;

                    case "creatures":
                        if (ArrayExpressionPart[1] == "subtype")
                        {
                            return CreatureSubtypeCount(ArrayExpressionPart[2]).ToString();
                        }
                        if (ArrayExpressionPart[1] == "minimummhp")
                        {
                            return CountCreaturesWithMaxHP(Convert.ToInt32(ArrayExpressionPart[2])).ToString();
                        }

                        break;

                    case "self":
                        switch (ArrayExpressionPart[1])
                        {
                            case "item":
                                switch (ArrayExpressionPart[2])
                                {
                                    case "mhp":
                                        if (Params.GlobalContext.SelfCreature.Item != null && Params.GlobalContext.SelfCreature.Item is CreatureCard)
                                        {
                                            return ((CreatureCard)Params.GlobalContext.SelfCreature.Item).MaxHP.ToString();
                                        }
                                        else
                                        {
                                            return "0";
                                        }
                                }

                                break;
                        }

                        break;
                }

                if (ReturnExpression != null)
                {
                    return ReturnExpression;
                }
                else
                {
                    throw new Exception(Input + " is invalid");
                }
            }
            else if (ArrayExpressionPart.Length == 2)
            {
                switch (ArrayExpressionPart[0])
                {
                    case "map":
                    case "game":
                        switch (ArrayExpressionPart[1])
                        {
                            case "turn":
                            case "turns":
                            case "gameturn":
                            case "gameturns":
                            case "turngame":
                            case "battleturn":
                            case "turnbattle":
                            case "mapturn":
                            case "turnmap":
                            case "playerturn":
                                return GameTurn().ToString();

                            case "symbolshops":
                                return CountSymbolShops().ToString();

                            default:
                                return Params.Map.DicMapVariables[ArrayExpressionPart[1]].ToString();
                        }

                    case "creatures":
                        return StatsFromCreatures(ArrayExpressionPart[1]);

                    case "battle":
                        if (ArrayExpressionPart[1] == "firecreatures")
                        {
                            return BattleFireCreatureCount().ToString();
                        }

                        throw new InvalidOperationException("Unknown battle value: " + ArrayExpressionPart[1]);

                    case "atk":
                    case "invader":
                        if (Params.GlobalContext.SelfCreature == null)
                        {
                            throw new Exception(Input + " is invalid");
                        }

                        return StatsFromCreature(Params.GlobalContext.SelfCreature, ArrayExpressionPart[1]);

                    case "def":
                    case "defender":
                        if (Params.GlobalContext.OpponentCreature == null)
                        {
                            throw new Exception(Input + " is invalid");
                        }

                        return StatsFromCreature(Params.GlobalContext.OpponentCreature, ArrayExpressionPart[1]);

                    case "owner":
                    case "ownercreature":
                    case "selfcreature":
                        return StatsFromCreature(Params.GlobalContext.SelfCreature, ArrayExpressionPart[1]);

                    case "opponent":
                    case "opponentcreature":
                        return StatsFromCreature(Params.GlobalContext.OpponentCreature, ArrayExpressionPart[1]);

                    case "self":
                        if (ArrayExpressionPart[1] == "mhp" || ArrayExpressionPart[1] == "terrainlevel" || ArrayExpressionPart[1] == "damagereceived"
                            || ArrayExpressionPart[1] == "normaldamagereceived")
                        {
                            return StatsFromCreature(Params.GlobalContext.SelfCreature, ArrayExpressionPart[1]);
                        }

                        return PlayerStatsFromPlayer(Params.GlobalContext.SelfCreature.Owner, ArrayExpressionPart[1]);

                    case "selfplayer":
                    case "ownerplayer":
                        return PlayerStatsFromPlayer(Params.GlobalContext.SelfCreature.Owner, ArrayExpressionPart[1]);

                    case "opponentplayer":
                        return PlayerStatsFromPlayer(Params.GlobalContext.OpponentCreature.Owner, ArrayExpressionPart[1]);

                    case "caster":
                        Player SpellUser = Params.Map.GlobalPlayerContext.ActivePlayer;
                        SpellActivationContext SpellContext = Params.GlobalContext.SpellContext;
                        if (SpellContext != null && SpellContext.SpellUser != null)
                        {
                            SpellUser = SpellContext.SpellUser;
                        }
                        return PlayerStatsFromPlayer(SpellUser, ArrayExpressionPart[1]);

                    case "targetplayer":
                        return PlayerStatsFromPlayer(Params.GlobalContext.SpellContext.Target, ArrayExpressionPart[1]);

                    case "sharedrandom":
                        return Params.GlobalContext.SpellContext.GetSharedRoll(Convert.ToInt32(ArrayExpressionPart[1])).ToString();

                    default:
                        if (ArrayExpressionPart[0].Contains("player"))
                        {
                            string[] ArrayPlayerValue = ArrayExpressionPart[0].Split(new[] { "player" }, StringSplitOptions.RemoveEmptyEntries);
                            if (ArrayPlayerValue.Length == 1)
                            {
                                int PlayerIndex = Convert.ToInt32(ArrayPlayerValue[0]) - 1;
                                if (PlayerIndex < 0 || Params.Map.ListPlayer.Count <= PlayerIndex)
                                {
                                    return "0";
                                }

                                Player ActivePlayer = Params.Map.ListPlayer[PlayerIndex];
                                switch (ArrayExpressionPart[1])
                                {
                                    case "exist":
                                    case "exists":
                                        if (ActivePlayer.TeamIndex >= 0)
                                        {
                                            return "1";
                                        }
                                        else
                                        {
                                            return "0";
                                        }

                                    case "count":
                                    case "creaturecount":
                                    case "creaturecountalive":
                                    case "creature count":
                                    case "creature count alive":
                                        int CreatureCountAlive = 0;
                                        foreach (TerrainSorcererStreet OccupiedTerritory in Params.Map.ListSummonedCreature)
                                        {
                                            if (OccupiedTerritory.PlayerOwner == ActivePlayer && OccupiedTerritory.DefendingCreature != null)
                                            {
                                                CreatureCountAlive++;
                                            }
                                        }
                                        return CreatureCountAlive.ToString();
                                }
                            }
                        }

                        throw new Exception(Input + " is invalid");
                }
            }
            else if (ArrayExpressionPart.Length == 1)
            {
                switch (ArrayExpressionPart[0])
                {
                    case "lapbonus":
                        return Params.GlobalContext.LapBonusAmount.ToString();

                    case "terrainlevel":
                        return Params.GlobalContext.ActiveTerrain.LandLevel.ToString();

                    case "creaturesdestroyed":
                        return CreaturesDestroyed().ToString();
                }

                return ArrayExpressionPart[0];
            }
            else
            {
                throw new Exception(Input + " is invalid");
            }
        }

        public string CreatureValueFromVariable(List<Player> ListPlayer, string[] ArrayExpressionPart)
        {
            string ReturnExpression = null;
            Player ActivePlayer = null;
            CreatureCard ActiveCreature = null;
            int UnitNumber = 0;
            bool UnitCount = false;
            switch (ArrayExpressionPart[1])
            {
                case "name":
                    ReturnExpression = "0";
                    foreach (TerrainSorcererStreet SummonedTerrain in Params.Map.ListSummonedCreature)
                    {
                        CreatureCard DefendingCreature = SummonedTerrain.DefendingCreature;
                        if (DefendingCreature != null && ListPlayer.Contains(SummonedTerrain.PlayerOwner) && DefendingCreature.Name.ToLower().Replace(" ", "") == ArrayExpressionPart[2])
                        {
                            if (UnitCount)
                            {
                                ++UnitNumber;
                            }
                            else
                            {
                                ActiveCreature = DefendingCreature;
                                ActivePlayer = SummonedTerrain.PlayerOwner;
                                ReturnExpression = "1";
                            }
                        }
                    }

                    if (UnitCount)
                    {
                        ReturnExpression = UnitNumber.ToString();
                    }

                    break;

                case "standing":
                    break;
            }

            if (ActiveCreature == null)
            {
                return ReturnExpression;
            }

            if (ArrayExpressionPart.Length >= 4)
            {
                ReturnExpression = StatsFromCreature(new BattleCreatureInfo(ActiveCreature, ActivePlayer, Params.Map.DicTeam[ActivePlayer.TeamIndex]), ArrayExpressionPart[3]);
            }

            return ReturnExpression;
        }

        private string StatsFromCreature(BattleCreatureInfo ActiveCreature, string Expression)
        {
            string ReturnExpression = null;

            switch (Expression)
            {
                case "name":
                case "leadername":
                case "currentleadername":
                    ReturnExpression = ActiveCreature.Creature.Name.ToLower().Replace(" ", "");
                    break;

                case "hp":
                case "hitpoint":
                case "hitpoints":
                    ReturnExpression = ActiveCreature.Creature.CurrentHP.ToString();
                    break;

                case "mhp":
                case "maxhp":
                case "hpmax":
                case "basehp":
                case "maxhitpoint":
                case "maxhitpoints":
                case "hitpointmax":
                case "hitpointsmax":
                    ReturnExpression = ActiveCreature.Creature.MaxHP.ToString();
                    break;

                case "st":
                case "strengt":
                    ReturnExpression = ActiveCreature.Creature.CurrentST.ToString();
                    break;

                case "age":
                    ReturnExpression = "0";
                    if (ActiveCreature.Creature.RaisedCreature != null)
                    {
                        ReturnExpression = ActiveCreature.Creature.RaisedCreature.Age.ToString();
                    }
                    break;

                case "sameelementcreatures":
                    int SameElementCreatureCount = 0;
                    foreach (CreatureCard.ElementalAffinity CreatureElement in ActiveCreature.Creature.GetCurrentAbilities(Params.GlobalContext.EffectActivationPhase).ArrayElementAffinity)
                    {
                        SameElementCreatureCount += CreatureElementCount(CreatureElement);
                    }
                    ReturnExpression = SameElementCreatureCount.ToString();
                    break;

                case "damageneutralized":
                case "damageneutralizedbyopponent":
                    ReturnExpression = ActiveCreature.DamageNeutralizedByOpponent.ToString();
                    break;

                case "damagereflected":
                    ReturnExpression = ActiveCreature.DamageReflectedByOpponent.ToString();
                    break;

                case "hitdamagereceived"://Scroll attacks included
                    ReturnExpression = ActiveCreature.DamageReceived.ToString();
                    break;

                case "normaldamagereceived"://Every attack of the battle, except scrolls
                    ReturnExpression = ActiveCreature.NormalAttackDamageReceived.ToString();
                    break;

                case "damagereceived":
                    BattleCreatureInfo Opponent = Params.GlobalContext.OpponentCreature;
                    if (ActiveCreature == Opponent)
                    {
                        Opponent = Params.GlobalContext.SelfCreature;
                    }
                    if (Opponent.Creature.GetCurrentAbilities(Params.GlobalContext.EffectActivationPhase).ScrollAttack)//Ignore scroll attacks
                    {
                        ReturnExpression = "0";
                    }
                    else
                    {
                        ReturnExpression = ActiveCreature.DamageReceived.ToString();
                    }
                    break;

                case "lapbonus":
                        return Params.GlobalContext.LapBonusAmount.ToString();

                    case "terrainlevel":
                    ReturnExpression = Params.GlobalContext.ActiveTerrain.LandLevel.ToString();
                    break;

                case "cardsinhand":
                    ReturnExpression = ActiveCreature.Owner.ListCardInHand.Count.ToString();
                    break;

                case "spellanditemcardsinhand":
                    int SpellAndItemCardCount = 0;
                    foreach (Card HandCard in ActiveCreature.Owner.ListCardInHand)
                    {
                        if (HandCard is SpellCard || HandCard is ItemCard)
                        {
                            SpellAndItemCardCount++;
                        }
                    }
                    ReturnExpression = SpellAndItemCardCount.ToString();
                    break;
            }

            return ReturnExpression;
        }

        private string StatsFromCreatures(string Expression)
        {
            string ReturnExpression = null;

            switch (Expression)
            {
                case "air":
                    ReturnExpression = CreatureElementCount(CreatureCard.ElementalAffinity.Air).ToString();
                    break;

                case "earth":
                    ReturnExpression = CreatureElementCount(CreatureCard.ElementalAffinity.Earth).ToString();
                    break;

                case "fire":
                    ReturnExpression = CreatureElementCount(CreatureCard.ElementalAffinity.Fire).ToString();
                    break;

                case "water":
                    ReturnExpression = CreatureElementCount(CreatureCard.ElementalAffinity.Water).ToString();
                    break;

                case "neutral":
                    ReturnExpression = CreatureElementCount(CreatureCard.ElementalAffinity.Neutral).ToString();
                    break;

                default://Count By Name
                    ReturnExpression = CreatureNameCount(Expression).ToString();
                    break;
            }

            return ReturnExpression;
        }

        private string PlayerStatsFromPlayer(Player ActivePlayer, string Expression)
        {
            string ReturnExpression = null;

            switch (Expression)
            {
                case "ownedterritories":
                    return ActivePlayer.ListSummonedCreature.Count.ToString();

                case "magicrank":
                    return Params.Map.GetMagicRank(ActivePlayer).ToString();

                case "lowestcreaturemaxhp":
                    int LowestCreatureMaxHP = int.MaxValue;
                    foreach (TerrainSorcererStreet OwnedTerritory in ActivePlayer.ListSummonedCreature)
                    {
                        LowestCreatureMaxHP = Math.Min(LowestCreatureMaxHP, OwnedTerritory.DefendingCreature.MaxHP);
                    }
                    return LowestCreatureMaxHP.ToString();

                case "highestterritorylevel":
                    int HighestTerritoryLevel = 0;
                    foreach (TerrainSorcererStreet OwnedTerritory in ActivePlayer.ListSummonedCreature)
                    {
                        HighestTerritoryLevel = Math.Max(HighestTerritoryLevel, OwnedTerritory.LandLevel);
                    }
                    return HighestTerritoryLevel.ToString();

                case "adjacentterritories":
                    return BattleTerrainBonuses.CountAdjacentTerritories(Params.GlobalContext.ListSummonedCreature, Params.GlobalContext.ActiveTerrain, ActivePlayer).ToString();

                case "battlechain":
                    return BattleTerrainBonuses.GetBattleChainLength(Params.GlobalContext, ActivePlayer).ToString();

                case "handspellcost":
                    int HandSpellCost = 0;
                    foreach (Card HandCard in ActivePlayer.ListCardInHand)
                    {
                        if (HandCard.CardType == SpellCard.SpellCardType && (ForecastSpellContext == null || HandCard != ForecastSpellContext.CastingCard))
                        {
                            if (ForecastSpellContext != null && SpellBoardValue.IsUnknownToAI(HandCard, ActivePlayer, ForecastSpellContext.SpellUser))
                            {
                                HandSpellCost += SpellBoardValue.UnknownCardCost;
                            }
                            else
                            {
                                HandSpellCost += HandCard.MagicCost;
                            }
                        }
                    }
                    return HandSpellCost.ToString();

                case "symbolvalue":
                    return Params.Map.SymbolEconomy.GetHoldingValue(ActivePlayer).ToString();

                case "standing":
                case "currentstanding":
                case "currentleadername":
                    ReturnExpression = GetOwnerTeam(ActivePlayer).Rank.ToString();
                    break;

                case "territories":
                    int TerritoryCount = 0;
                    foreach (byte TerritoryCountForElement in GetOwnerTeam(ActivePlayer).DicCreatureCountByElementType.Values)
                    {
                        TerritoryCount += TerritoryCountForElement;
                    }
                    ReturnExpression = TerritoryCount.ToString();
                    break;

                case "airterritories":
                    ReturnExpression = CountTerritories(ActivePlayer, TerrainSorcererStreet.AirElement).ToString();
                    break;

                case "earthterritories":
                    ReturnExpression = CountTerritories(ActivePlayer, TerrainSorcererStreet.EarthElement).ToString();
                    break;

                case "fireterritories":
                    ReturnExpression = CountTerritories(ActivePlayer, TerrainSorcererStreet.FireElement).ToString();
                    break;

                case "waterterritories":
                    ReturnExpression = CountTerritories(ActivePlayer, TerrainSorcererStreet.WaterElement).ToString();
                    break;

                case "neutralterritories":
                    ReturnExpression = CountTerritories(ActivePlayer, TerrainSorcererStreet.NeutralElement).ToString();
                    break;

                case "magic":
                case "gold":
                    int Gold = ActivePlayer.Gold;
                    if (ForecastSpellContext != null)
                    {
                        if (ActivePlayer == ForecastSpellContext.SpellUser)
                        {
                            Gold = SpellUserGold;
                        }
                        else if (ActivePlayer == ForecastSpellContext.Target)
                        {
                            Gold = TargetGold;
                        }
                    }
                    ReturnExpression = Gold.ToString();
                    break;

                case "lap":
                    ReturnExpression = ActivePlayer.CompletedLaps.ToString();
                    break;

                case "lapnumber":
                    ReturnExpression = checked(ActivePlayer.CompletedLaps + 1).ToString();
                    break;

                case "hand":
                case "cardsinhand":
                    int CardsInHand = ActivePlayer.ListCardInHand.Count;
                    if (ForecastSpellContext != null && ActivePlayer == ForecastSpellContext.SpellUser)
                    {
                        CardsInHand -= CardsPaid;
                    }
                    ReturnExpression = CardsInHand.ToString();
                    break;

                case "items":
                    int TotalItemCards = 0;
                    foreach (Card HandCard in ActivePlayer.ListCardInHand)
                    {
                        if (HandCard.CardType == ItemCard.ItemCardType)
                        {
                            ++TotalItemCards;
                        }
                    }
                    ReturnExpression = TotalItemCards.ToString();
                    break;

                case "spells":
                    int TotalSpellCards = 0;
                    foreach (Card HandCard in ActivePlayer.ListCardInHand)
                    {
                        if (HandCard.CardType == SpellCard.SpellCardType)
                        {
                            ++TotalSpellCards;
                        }
                    }
                    ReturnExpression = TotalSpellCards.ToString();
                    break;

                case "deck":
                    ReturnExpression = ActivePlayer.ListCardInDeck.Count.ToString();
                    break;

                case "remainingdeck":
                    ReturnExpression = ActivePlayer.ListRemainingCardInDeck.Count.ToString();
                    break;

                case "airsymbols":
                    ReturnExpression = ActivePlayer.DicOwnedSymbols[CreatureCard.ElementalAffinity.Air].ToString();
                    break;

                case "earthsymbols":
                    ReturnExpression = ActivePlayer.DicOwnedSymbols[CreatureCard.ElementalAffinity.Earth].ToString();
                    break;

                case "firesymbols":
                    ReturnExpression = ActivePlayer.DicOwnedSymbols[CreatureCard.ElementalAffinity.Fire].ToString();
                    break;

                case "watersymbols":
                    ReturnExpression = ActivePlayer.DicOwnedSymbols[CreatureCard.ElementalAffinity.Water].ToString();
                    break;

                case "neutralsymbols":
                    ReturnExpression = ActivePlayer.DicOwnedSymbols[CreatureCard.ElementalAffinity.Neutral].ToString();
                    break;

                case "symbols":
                    int Total = 0;
                    foreach (int TotalSymbol in ActivePlayer.DicOwnedSymbols.Values)
                    {
                        Total += TotalSymbol;
                    }
                    ReturnExpression = Total.ToString();
                    break;
            }

            return ReturnExpression;
        }

        private int CountSymbolShops()
        {
            int SymbolShopCount = 0;
            foreach (TerrainSorcererStreet BoardSquare in Params.Map.GetBoardSquares())
            {
                if (BoardSquare is TempleTerrain)
                {
                    SymbolShopCount++;
                }
            }

            return SymbolShopCount;
        }

        private int CountCreaturesWithMaxHP(int MinimumMaxHP)
        {
            int CreatureCount = 0;
            foreach (TerrainSorcererStreet Territory in Params.GlobalContext.ListSummonedCreature)
            {
                if (Territory.DefendingCreature.MaxHP >= MinimumMaxHP)
                {
                    CreatureCount++;
                }
            }

            return CreatureCount;
        }

        protected virtual int GameTurn()
        {
            return Params.Map.GameTurn;
        }

        protected virtual int CreaturesDestroyed()
        {
            return Params.Map.TotalCreaturesDestroyed;
        }

        protected virtual int CreatureElementCount(CreatureCard.ElementalAffinity Element)
        {
            byte Count;
            if (Params.Map.DicCreatureCountByElementType.TryGetValue(Element, out Count))
            {
                return Count;
            }
            return 0;
        }

        protected virtual int CreatureNameCount(string CreatureName)
        {
            int CreatureCount = 0;
            string SoughtName = CreatureName.ToLower();
            foreach (TerrainSorcererStreet Territory in Params.Map.ListSummonedCreature)
            {
                if (Territory.DefendingCreature != null && Territory.DefendingCreature.Name.ToLower().Replace(" ", "") == SoughtName)
                {
                    CreatureCount++;
                }
            }
            return CreatureCount;
        }

        protected virtual int CreatureSubtypeCount(string Subtype)
        {
            return CountStationedSubtype(Params.Map.ListSummonedCreature, Subtype);
        }

        protected static int CountStationedSubtype(List<TerrainSorcererStreet> ListSummonedCreature, string Subtype)
        {
            int CreatureCount = 0;
            foreach (TerrainSorcererStreet Territory in ListSummonedCreature)
            {
                if (Territory.DefendingCreature != null && string.Equals(Territory.DefendingCreature.Subtype, Subtype, StringComparison.OrdinalIgnoreCase))
                {
                    CreatureCount++;
                }
            }

            return CreatureCount;
        }

        protected virtual int BattleFireCreatureCount()
        {
            List<TerrainSorcererStreet> ListSummonedCreature = Params.Map.ListSummonedCreature;
            int FireCreatureCount = CountStationedFireCreatures(ListSummonedCreature);
            FireCreatureCount += RemovedCombatantFireCreature(ListSummonedCreature, Params.GlobalContext.InvaderCreature);
            FireCreatureCount += RemovedCombatantFireCreature(ListSummonedCreature, Params.GlobalContext.DefenderCreature);
            return FireCreatureCount;
        }

        protected static int CountStationedFireCreatures(List<TerrainSorcererStreet> ListSummonedCreature)
        {
            int FireCreatureCount = 0;
            if (ListSummonedCreature == null)
            {
                return 0;
            }
            foreach (TerrainSorcererStreet Territory in ListSummonedCreature)
            {
                if (Territory != null && HasPrintedFire(Territory.DefendingCreature))
                {
                    FireCreatureCount++;
                }
            }
            return FireCreatureCount;
        }

        private int RemovedCombatantFireCreature(List<TerrainSorcererStreet> ListSummonedCreature, BattleCreatureInfo Combatant)
        {
            if (Combatant == null || Combatant.Creature == null || Combatant.Creature.GamePiece == null || !HasPrintedFire(Combatant.Creature))
            {
                return 0;
            }
            if (ListSummonedCreature != null)
            {
                foreach (TerrainSorcererStreet Territory in ListSummonedCreature)
                {
                    if (Territory != null && Territory.DefendingCreature == Combatant.Creature)
                    {
                        return 0;
                    }
                }
            }

            SorcererStreetMap Map = Params.Map;
            TerrainSorcererStreet Land = Map.GetTerrain(Combatant.Creature.GamePiece.Position);
            if (Land == null || Land.DefendingCreature != null)
            {
                return 0;
            }
            Vector3 SummonPosition = Land.WorldPosition + new Vector3(Map.TileSize.X / 2, Map.TileSize.Y / 2, 0);
            Vector3 Position = Combatant.Creature.GamePiece.Position;
            if (Position.X != SummonPosition.X || Position.Y != SummonPosition.Y)
            {
                return 0;
            }
            return 1;
        }

        private static bool HasPrintedFire(CreatureCard Creature)
        {
            if (Creature == null)
            {
                return false;
            }
            CardAbilities Abilities = Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            return Array.IndexOf(Abilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Fire) >= 0;
        }
    }
}
