using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelTerrainChange : ActionPanelSorcererStreet
    {
        private const string PanelName = "Terrain Change";
        private const int MinimumKeptChain = 2;
        private const int MinimumChangeHP = 21;
        private const int TerritoryAbilityChangeScore = 40;
        private const int BoostChangeScore = 30;
        private const int ArmorChangeScore = 20;
        private const int NonSingleElementChangeScore = 200;
        private static readonly List<string> ListElement = new List<string>
        {
            TerrainSorcererStreet.FireElement,
            TerrainSorcererStreet.WaterElement,
            TerrainSorcererStreet.EarthElement,
            TerrainSorcererStreet.AirElement
        };

        private int OwnerIndex;
        private Player Owner;
        private TerrainSorcererStreet Territory;
        private string AIElement;
        private double AITimer;

        public ActionPanelTerrainChange(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelTerrainChange(SorcererStreetMap Map, int OwnerIndex, TerrainSorcererStreet Territory, string AIElement = "")
            : this(Map)
        {
            this.OwnerIndex = OwnerIndex;
            Owner = Map.ListPlayer[OwnerIndex];
            this.Territory = Territory;
            this.AIElement = AIElement;
        }

        public static void ChangeTerrainElement(SorcererStreetMap Map, TerrainSorcererStreet TargetTerritory, string NewTerrainType)
        {
            byte TerrainTypeIndex = Convert.ToByte(Map.TerrainHolder.ListTerrainType.IndexOf(NewTerrainType));

            if (TargetTerritory.DefendingCreature != null && TargetTerritory.PlayerOwner != null)
            {
                Team OwnerTeam = Map.DicTeam[TargetTerritory.PlayerOwner.TeamIndex];
                OwnerTeam.DecreaseChainLevels(TargetTerritory.TerrainTypeIndex);
                OwnerTeam.IncreaseChainLevels(TerrainTypeIndex);
            }

            TargetTerritory.TerrainTypeIndex = TerrainTypeIndex;
            Map.RefreshLandBorders();

            Map.UpdateTotalMagic();
        }

        public static void ChangeMorphLandElement(SorcererStreetMap Map, TerrainSorcererStreet PlacementTerritory, CreatureCard PlacedCreature)
        {
            if (Map.TerrainHolder.ListTerrainType[PlacementTerritory.TerrainTypeIndex] != TerrainSorcererStreet.MorphElement)
            {
                return;
            }

            ChangeTerrainElement(Map, PlacementTerritory, TerrainSorcererStreet.GetMorphLandElement(Map, PlacedCreature));
            Map.RelocationLandChanges.StartLandChange(PlacementTerritory);
        }

        public static int GetChangePrice(SorcererStreetMap Map, TerrainSorcererStreet Territory)
        {
            int CreaturePrice = Territory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).TerrainChangePrice;
            if (CreaturePrice >= 0)
            {
                return CreaturePrice;
            }

            int Price = Territory.LandLevel * 100;
            if (ListElement.Contains(Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex]))
            {
                Price += 200;
            }
            return Price;
        }

        public static bool CanChangeTerrain(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory)
        {
            return LandAllowsTerrainChange(Map, Owner, Territory) && Owner.Gold >= GetChangePrice(Map, Territory);
        }

        public static bool ChangeBlockedByMagic(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory)
        {
            return LandAllowsTerrainChange(Map, Owner, Territory) && Owner.Gold < GetChangePrice(Map, Territory);
        }

        private static bool LandAllowsTerrainChange(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory)
        {
            if (Territory.PlayerOwner != Owner || Territory.DefendingCreature == null)
            {
                return false;
            }

            string CurrentElement = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            if (!ListElement.Contains(CurrentElement) && CurrentElement != TerrainSorcererStreet.NeutralElement && CurrentElement != TerrainSorcererStreet.MultiElement
                && CurrentElement != TerrainSorcererStreet.MorphElement)
            {
                return false;
            }

            foreach (string Element in ListElement)
            {
                if (IsAvailableElement(Map, CurrentElement, Element))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsAvailableElement(SorcererStreetMap Map, string CurrentElement, string NewElement)
        {
            return ListElement.Contains(NewElement) && NewElement != CurrentElement && Map.TerrainHolder.ListTerrainType.Contains(NewElement);
        }

        private bool BuyTerrainChange(string NewElement)
        {
            string CurrentElement = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            if (!CanChangeTerrain(Map, Owner, Territory) || !IsAvailableElement(Map, CurrentElement, NewElement))
            {
                return false;
            }

            Owner.Gold -= GetChangePrice(Map, Territory);
            ChangeTerrainElement(Map, Territory, NewElement);
            Map.ActivateLandCommand(Territory);
            Map.PayTollAndEndPlayerPhase();
            return true;
        }

        public static bool CanChangeTerrainForAI(AITerritoryCommands Decision)
        {
            foreach (TerrainSorcererStreet OwnedTerritory in Decision.ListOwnedTerritory)
            {
                if (IsTerrainChangeAffordableAI(Decision, OwnedTerritory) && !Decision.IsVulnerableAI(OwnedTerritory) && IsLandElementChangedForAI(Decision, OwnedTerritory))
                {
                    return true;
                }
            }

            return false;
        }

        public static TerrainSorcererStreet GetTerrainChangeForAI(AITerritoryCommands Decision, out string NewElement)
        {
            NewElement = "";
            List<AIScoredTerritory> ListScoredTerritory = new List<AIScoredTerritory>();
            foreach (TerrainSorcererStreet OwnedTerritory in Decision.ListOwnedTerritory)
            {
                CreatureCard LandCreature = OwnedTerritory.DefendingCreature;
                CardAbilities CreatureAbilities = LandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
                if (IsTerrainChangeAffordableAI(Decision, OwnedTerritory) && AITerritoryCommands.HasElementAI(CreatureAbilities) && LandCreature.CurrentHP >= MinimumChangeHP
                    && IsLandElementChangedForAI(Decision, OwnedTerritory) && GetNewElementsAI(Decision, OwnedTerritory).Count > 0)
                {
                    AIScoredTerritory.InsertByScore(ListScoredTerritory, new AIScoredTerritory(OwnedTerritory, GetTerrainChangeScoreAI(Decision, OwnedTerritory)));
                }
            }

            for (int S = 0; S < ListScoredTerritory.Count; S++)
            {
                if (!AITerritoryCommands.IsScoredTerritorySkippedAI(S, ListScoredTerritory.Count))
                {
                    TerrainSorcererStreet ScoredTerritory = ListScoredTerritory[S].Territory;
                    List<string> ListNewElement = GetNewElementsAI(Decision, ScoredTerritory);
                    NewElement = ListNewElement[RandomHelper.Next(ListNewElement.Count)];
                    return ScoredTerritory;
                }
            }

            return null;
        }

        private static bool IsTerrainChangeAffordableAI(AITerritoryCommands Decision, TerrainSorcererStreet Territory)
        {
            return CanChangeTerrain(Decision.Map, Decision.ActivePlayer, Territory) && GetChangePrice(Decision.Map, Territory) <= Decision.SpendableGold;
        }

        private static bool IsLandElementChangedForAI(AITerritoryCommands Decision, TerrainSorcererStreet Territory)
        {
            string TerrainType = Decision.GetTerrainType(Territory);
            CardAbilities CreatureAbilities = Territory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            if (!AITerritoryCommands.IsSingleElementLand(TerrainType))
            {
                return AITerritoryCommands.HasElementAI(CreatureAbilities) && !CreatureAbilities.LandEffectNoLimit;
            }

            if (AITerritoryCommands.HasLandElementAI(CreatureAbilities, TerrainType))
            {
                return false;
            }

            int CurrentElementLandCount = Decision.GetTeamLandCountAI(Territory, TerrainType);
            if (CurrentElementLandCount < MinimumKeptChain)
            {
                return true;
            }

            foreach (string CreatureElement in AITerritoryCommands.GetCreatureElementsAI(CreatureAbilities))
            {
                if (CurrentElementLandCount < Decision.GetTeamLandCountAI(Territory, CreatureElement))
                {
                    return true;
                }
            }

            return false;
        }

        private static long GetTerrainChangeScoreAI(AITerritoryCommands Decision, TerrainSorcererStreet Territory)
        {
            string TerrainType = Decision.GetTerrainType(Territory);
            CreatureCard LandCreature = Territory.DefendingCreature;
            long BestElementScore = 0;
            foreach (string CreatureElement in AITerritoryCommands.GetCreatureElementsAI(LandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant)))
            {
                if (CreatureElement != TerrainType)
                {
                    BestElementScore = Math.Max(BestElementScore, Convert.ToInt64(Decision.GetTeamLandCountAI(Territory, CreatureElement)) * LandCreature.CurrentHP * Territory.LandLevel);
                }
            }

            long Score = BestElementScore + GetCreatureBonusForTerrainChangeAI(Decision, Territory);
            if (!AITerritoryCommands.IsSingleElementLand(TerrainType))
            {
                Score += NonSingleElementChangeScore;
            }

            return Score;
        }

        private static int GetCreatureBonusForTerrainChangeAI(AITerritoryCommands Decision, TerrainSorcererStreet Territory)
        {
            CreatureCard LandCreature = Territory.DefendingCreature;
            AIEffectPreview CreaturePreview = new AIEffectPreview(new AIExpectedCreatureState(Territory));
            CreaturePreview.PreviewCardEffects(Decision.Map.SorcererStreetParams, LandCreature);
            int Bonus = CreaturePreview.ExpectedCreatureState.TerrainChangeScore;
            if (LandCreature.TerritoryAbility != null)
            {
                Bonus += TerritoryAbilityChangeScore;
            }

            if (LandCreature.HasActivationForRequirement(ActionPanelBattleBoostPhase.RequirementName))
            {
                Bonus += BoostChangeScore;
            }

            if (Array.IndexOf(LandCreature.ArrayItemLimit, ItemCard.ItemTypes.Armor) < 0)
            {
                Bonus += ArmorChangeScore;
            }

            return Bonus;
        }

        private static List<string> GetNewElementsAI(AITerritoryCommands Decision, TerrainSorcererStreet Territory)
        {
            string CurrentElement = Decision.GetTerrainType(Territory);
            List<string> ListNewElement = new List<string>();
            foreach (string CreatureElement in AITerritoryCommands.GetCreatureElementsAI(Territory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant)))
            {
                if (IsAvailableElement(Decision.Map, CurrentElement, CreatureElement))
                {
                    ListNewElement.Add(CreatureElement);
                }
            }

            return ListNewElement;
        }

        public static long GetElementChangeValue(SorcererStreetMap Map, TerrainSorcererStreet Territory, string NewElement, int LandLevel)
        {
            int NewElementIndex = Map.TerrainHolder.ListTerrainType.IndexOf(NewElement);
            if (NewElementIndex < 0 || NewElementIndex == Territory.TerrainTypeIndex)
            {
                return 0;
            }

            string CurrentElement = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            Player Owner = Territory.PlayerOwner;
            Area TerritoryArea = Map.GetTerrainArea(Territory);
            bool ChainPairedElements = Map.GetGlobalCreatureAbilities().ChainPairedElements;
            int CurrentChain = Map.GetTerrainChainLevel(Territory, ChainPairedElements);
            int NewChain = 1;
            foreach (TerrainSorcererStreet OtherTerritory in Map.ListSummonedCreature)
            {
                if (OtherTerritory != Territory && OtherTerritory.PlayerOwner.TeamIndex == Owner.TeamIndex && TerritoryArea.ListTerrainInArea.Contains(OtherTerritory)
                    && Map.HaveChainedElements(OtherTerritory.TerrainTypeIndex, Convert.ToByte(NewElementIndex), ChainPairedElements))
                {
                    NewChain++;
                }
            }

            CardAbilities DefenderAbilities = Territory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            int CurrentLandHP = BattleTerrainBonuses.GetLandBonus(DefenderAbilities, CurrentElement, LandLevel);
            int NewLandHP = BattleTerrainBonuses.GetLandBonus(DefenderAbilities, NewElement, LandLevel);
            int NewLandValue = Territory.CalculateValue(NewChain, LandLevel);
            long Gain = Convert.ToInt64(NewLandValue) - Territory.CalculateValue(CurrentChain, LandLevel) + Convert.ToInt64(NewLandHP - CurrentLandHP) * NewLandValue / 100;
            foreach (TerrainSorcererStreet OtherTerritory in Map.ListSummonedCreature)
            {
                if (OtherTerritory == Territory || OtherTerritory.PlayerOwner.TeamIndex != Owner.TeamIndex || Map.GetTerrainArea(OtherTerritory) != TerritoryArea)
                {
                    continue;
                }

                bool SharesCurrentChain = Map.HaveChainedElements(OtherTerritory.TerrainTypeIndex, Territory.TerrainTypeIndex, ChainPairedElements);
                bool SharesNewChain = Map.HaveChainedElements(OtherTerritory.TerrainTypeIndex, Convert.ToByte(NewElementIndex), ChainPairedElements);
                if (SharesCurrentChain && !SharesNewChain)
                {
                    Gain += Convert.ToInt64(OtherTerritory.CalculateValue(CurrentChain - 1)) - OtherTerritory.CalculateValue(CurrentChain);
                }
                else if (SharesNewChain && !SharesCurrentChain)
                {
                    Gain += Convert.ToInt64(OtherTerritory.CalculateValue(NewChain)) - OtherTerritory.CalculateValue(NewChain - 1);
                }
            }
            return Gain;
        }

        public override void OnSelect()
        {
            ActionMenuCursor = 0;
            AITimer = 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Owner.IsAIControlled())
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer < 0.6)
                {
                    return;
                }

                AITimer = 0;
                int TargetRow = ListElement.IndexOf(AIElement);
                if (TargetRow < 0)
                {
                    RemoveFromPanelList(this);
                    return;
                }
                if (ActionMenuCursor < TargetRow)
                {
                    ++ActionMenuCursor;
                    SorcererStreetAudio.PlayMenuCursor(Map);
                    return;
                }
                if (ActionMenuCursor > TargetRow)
                {
                    --ActionMenuCursor;
                    SorcererStreetAudio.PlayMenuCursor(Map);
                    return;
                }
                if (BuyTerrainChange(ListElement[ActionMenuCursor]))
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                }
                else
                {
                    RemoveFromPanelList(this);
                }
                return;
            }

            if (InputHelper.InputUpPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + ListElement.Count) % (ListElement.Count + 1);
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputDownPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + 1) % (ListElement.Count + 1);
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                RemoveFromPanelList(this);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                if (ActionMenuCursor == ListElement.Count)
                {
                    SorcererStreetAudio.PlayMenuCancel(Map);
                    RemoveFromPanelList(this);
                }
                else if (BuyTerrainChange(ListElement[ActionMenuCursor]))
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                }
                else if (ChangeBlockedByMagic(Map, Owner, Territory))
                {
                    SorcererStreetAudio.PlayInsufficientMagic(Map);
                }
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            OwnerIndex = BR.ReadInt32();
            Owner = Map.ListPlayer[OwnerIndex];
            Territory = Map.ReadTerritory(BR);
            AIElement = BR.ReadString();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(OwnerIndex);
            Map.WriteTerritory(BW, Territory);
            BW.AppendString(AIElement);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelTerrainChange(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, Owner);
            ActionPanelPlayerDefault.DrawLandInformationBottom(g, Map, Territory);

            float Ratio = Constants.Height / 720f;
            float WindowX = 691 * Ratio;
            float WindowY = 52 * Ratio;
            int ReturnRowY = 60 + 36 * ListElement.Count;
            string CurrentElement = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            bool CanAffordChange = CanChangeTerrain(Map, Owner, Territory);
            int Price = GetChangePrice(Map, Territory);

            MenuHelper.DrawNamedBox(g, "Menu", new Vector2(WindowX, WindowY), Convert.ToInt32(493 * Ratio), Convert.ToInt32((ReturnRowY + 59) * Ratio));
            g.DrawString(Map.fntMenuText, "Make it what terrain?", new Vector2(WindowX + 40 * Ratio, WindowY + 24 * Ratio), Color.White);

            float RowY = WindowY + 60 * Ratio;
            foreach (string Element in ListElement)
            {
                Color TextColor = Color.Gray;
                if (CanAffordChange && IsAvailableElement(Map, CurrentElement, Element))
                {
                    TextColor = Color.White;
                }

                g.DrawString(Map.fntMenuText, Element, new Vector2(WindowX + 70 * Ratio, RowY), TextColor);
                MenuHelper.DrawIcon(g, Map.Symbols.sprMenuG, new Vector2(WindowX + 340 * Ratio, RowY - Ratio));
                g.DrawStringRightAligned(Map.fntMenuText, Price.ToString(), new Vector2(WindowX + 438 * Ratio, RowY), TextColor);
                RowY += 36 * Ratio;
            }

            g.DrawString(Map.fntMenuText, "Return", new Vector2(WindowX + 70 * Ratio, WindowY + ReturnRowY * Ratio), Color.White);

            if (ActionMenuCursor >= 0)
            {
                MenuHelper.DrawFingerIcon(g, new Vector2(WindowX - 26 * Ratio, WindowY + (60 + 36 * ActionMenuCursor) * Ratio), Ratio);
            }
        }
    }
}
