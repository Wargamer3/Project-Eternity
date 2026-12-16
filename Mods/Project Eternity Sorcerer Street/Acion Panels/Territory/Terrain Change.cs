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
            if (!Map.IsServer)
            {
                Map.Reset();
            }

            Map.UpdateTotalMagic();
        }

        /// <summary>A morph land takes the element of the creature placed on it.</summary>
        public static void ChangeMorphLandElement(SorcererStreetMap Map, TerrainSorcererStreet PlacementTerritory, CreatureCard PlacedCreature)
        {
            if (Map.TerrainHolder.ListTerrainType[PlacementTerritory.TerrainTypeIndex] != TerrainSorcererStreet.MorphElement)
            {
                return;
            }

            ChangeTerrainElement(Map, PlacementTerritory, TerrainSorcererStreet.GetMorphLandElement(PlacedCreature));
            Map.RelocationLandChanges.StartLandChange(PlacementTerritory);
        }

        public static int GetChangePrice(string CurrentElement, int LandLevel)
        {
            int Price = LandLevel * 100;
            if (ListElement.Contains(CurrentElement))
            {
                Price += 200;
            }
            return Price;
        }

        public static bool CanChangeTerrain(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory)
        {
            string CurrentElement;
            if (!LandAllowsTerrainChange(Map, Owner, Territory, out CurrentElement))
            {
                return false;
            }

            return Owner.Gold >= GetChangePrice(CurrentElement, Territory.LandLevel);
        }

        public static bool ChangeBlockedByMagic(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory)
        {
            string CurrentElement;
            if (!LandAllowsTerrainChange(Map, Owner, Territory, out CurrentElement))
            {
                return false;
            }

            return Owner.Gold < GetChangePrice(CurrentElement, Territory.LandLevel);
        }

        private static bool LandAllowsTerrainChange(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory, out string CurrentElement)
        {
            CurrentElement = "";
            if (Territory.PlayerOwner != Owner || Territory.DefendingCreature == null)
            {
                return false;
            }

            CurrentElement = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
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

            Owner.Gold -= GetChangePrice(CurrentElement, Territory.LandLevel);
            ChangeTerrainElement(Map, Territory, NewElement);
            Map.EndPlayerPhase();
            return true;
        }

        public static string GetBestElementForAI(SorcererStreetMap Map, Player Owner, TerrainSorcererStreet Territory, out long BestGain)
        {
            BestGain = 0;
            if (!CanChangeTerrain(Map, Owner, Territory))
            {
                return "";
            }

            string CurrentElement = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            int Price = GetChangePrice(CurrentElement, Territory.LandLevel);
            if (Owner.Gold - Price < Owner.Inventory.Character.Character.PlayerCharacterAIParameter.GetGoldReserve())
            {
                return "";
            }

            string BestElement = "";
            foreach (string NewElement in ListElement)
            {
                if (!IsAvailableElement(Map, CurrentElement, NewElement))
                {
                    continue;
                }

                long Gain = GetElementChangeValue(Map, Territory, NewElement, Territory.LandLevel) - Price;
                if (Gain > BestGain)
                {
                    BestGain = Gain;
                    BestElement = NewElement;
                }
            }
            return BestElement;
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
            int CurrentChain = Map.GetTerrainChainLevel(Territory);
            int NewChain = 1;
            foreach (TerrainSorcererStreet OtherTerritory in Map.ListSummonedCreature)
            {
                if (OtherTerritory.PlayerOwner.TeamIndex == Owner.TeamIndex && OtherTerritory.TerrainTypeIndex == NewElementIndex && (TerritoryArea == null
                    || TerritoryArea.ListTerrainInArea.Contains(OtherTerritory)))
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

                if (OtherTerritory.TerrainTypeIndex == Territory.TerrainTypeIndex)
                {
                    Gain += Convert.ToInt64(OtherTerritory.CalculateValue(CurrentChain - 1)) - OtherTerritory.CalculateValue(CurrentChain);
                }
                else if (OtherTerritory.TerrainTypeIndex == NewElementIndex)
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
            if (!Owner.IsPlayerControlled)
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

        public override void Draw(CustomSpriteBatch Batch)
        {
            ActionPanelPlayerDefault.DrawLandInformationTop(Batch, Map, Territory);
            string CurrentElement = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            bool CanAffordChange = CanChangeTerrain(Map, Owner, Territory);
            int Price = GetChangePrice(CurrentElement, Territory.LandLevel);
            int LineHeight = Map.fntMenuText.LineSpacing + 8;
            int BoxWidth = Math.Min(360, Constants.Width - 32);
            int BoxX = Constants.Width - BoxWidth - 24;
            int BoxY = Constants.Height / 7;
            MenuHelper.DrawNamedBox(Batch, "Menu", new Vector2(BoxX, BoxY), BoxWidth, 7 * LineHeight);

            int TextX = BoxX + 42;
            int TextY = BoxY + 12;
            Batch.DrawString(Map.fntMenuText, "Change terrain to which element?", new Vector2(TextX, TextY), Color.White);
            TextY += LineHeight;
            for (int E = 0; E < ListElement.Count; E++)
            {
                string Element = ListElement[E];
                Color TextColor = Color.Gray;
                if (CanAffordChange && IsAvailableElement(Map, CurrentElement, Element))
                {
                    TextColor = Color.White;
                }
                Batch.DrawString(Map.fntMenuText, Element, new Vector2(TextX, TextY), TextColor);
                Batch.DrawStringRightAligned(Map.fntMenuText, Price + "G", new Vector2(BoxX + BoxWidth - 20, TextY), TextColor);
                TextY += LineHeight;
            }
            Batch.DrawString(Map.fntMenuText, "Return", new Vector2(TextX, TextY), Color.White);

            if (ActionMenuCursor >= 0)
            {
                MenuHelper.DrawFingerIcon(Batch, new Vector2(BoxX + 4, BoxY + 12 + LineHeight * (ActionMenuCursor + 1)));
            }
        }
    }
}
