using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelTerritoryActions : ActionPanelSorcererStreet
    {
        private const string PanelName = "Territory Actions";

        protected int ActivePlayerIndex;
        protected Player ActivePlayer;
        protected TerrainSorcererStreet ActiveTerrain;
        protected bool HasTerritoryAbility;
        private int TerritoryAbilityCost;
        private readonly bool AllowExchange = true;
        private bool HasCreatureExchange;
        private int AIMenuIndex = -1;
        private TerrainSorcererStreet AIDestination;
        private int AIUpgradeLevel;
        private string AIElement = "";
        private CreatureCard AIReplacement;
        private TerrainSorcererStreet AIAbilityTarget;
        private bool AICommandSent;
        private double AITimer;

        public ActionPanelTerritoryActions(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        protected ActionPanelTerritoryActions(string Name, SorcererStreetMap Map)
            : base(Name, Map, false)
        {
        }

        public ActionPanelTerritoryActions(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet ActiveTerrain, bool AllowExchange = true)
            : this(PanelName, Map, ActivePlayerIndex, ActiveTerrain)
        {
            this.AllowExchange = AllowExchange;
        }

        public ActionPanelTerritoryActions(string PanelName, SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet ActiveTerrain)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            this.ActiveTerrain = ActiveTerrain;
        }

        public void SetAITerritoryLevelUp(int UpgradeLevel)
        {
            SetAITerritoryAction(0, null, UpgradeLevel, "", null, null);
        }

        public void SetAITerrainChange(string Element)
        {
            SetAITerritoryAction(1, null, 0, Element, null, null);
        }

        public void SetAICreatureMovement(TerrainSorcererStreet Destination)
        {
            SetAITerritoryAction(2, Destination, 0, "", null, null);
        }

        public void SetAITerritoryAbility(TerrainSorcererStreet Target)
        {
            SetAITerritoryAction(4, null, 0, "", null, Target);
        }

        public void SetAITerritoryAction(int MenuIndex, TerrainSorcererStreet Destination, int UpgradeLevel, string Element, CreatureCard Replacement, TerrainSorcererStreet AbilityTarget)
        {
            AIMenuIndex = MenuIndex;
            AIDestination = Destination;
            AIUpgradeLevel = UpgradeLevel;
            AIElement = Element;
            AIReplacement = Replacement;
            AIAbilityTarget = AbilityTarget;
        }

        public override void OnSelect()
        {
            HasTerritoryAbility = ActionPanelUseTerritoryAbility.HasTerritoryAbility(Map, ActivePlayer, ActiveTerrain);
            if (HasTerritoryAbility)
            {
                TerritoryAbilityCost = ActionPanelUseTerritoryAbility.GetTerritoryAbilityCost(ActiveTerrain);
            }
            HasCreatureExchange = AllowExchange && ActionPanelCreatureExchange.GetReplacements(Map, ActivePlayer, ActiveTerrain).Count > 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (AIMenuIndex >= 0 && !ActivePlayer.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer < 0.6)
                {
                    return;
                }

                AITimer = 0;
                if (ActionMenuCursor < AIMenuIndex)
                {
                    ++ActionMenuCursor;
                    SorcererStreetAudio.PlayMenuCursor(Map);
                    return;
                }
                if (ActionMenuCursor > AIMenuIndex)
                {
                    --ActionMenuCursor;
                    SorcererStreetAudio.PlayMenuCursor(Map);
                    return;
                }

                ChooseMenuEntry();
                AIMenuIndex = -1;
                AICommandSent = true;
                return;
            }

            if (AICommandSent && !ActivePlayer.IsPlayerControlled)
            {
                RemoveFromPanelList(this);
                return;
            }

            int LastActionMenuIndex = 4;
            if (HasTerritoryAbility)
            {
                LastActionMenuIndex = 5;
            }

            if (InputHelper.InputUpPressed())
            {
                if (--ActionMenuCursor < 0)
                {
                    ActionMenuCursor = LastActionMenuIndex;
                }
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputDownPressed())
            {
                if (++ActionMenuCursor > LastActionMenuIndex)
                {
                    ActionMenuCursor = 0;
                }
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                ChooseMenuEntry();
            }
            else if (InputHelper.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                RemoveFromPanelList(this);
            }
        }

        private void ChooseMenuEntry()
        {
            switch (ActionMenuCursor)
            {
                case 0:
                    if (ActionPanelTerrainLevelUpCommands.CanUpgrade(ActivePlayer, ActiveTerrain))
                    {
                        SorcererStreetAudio.PlayMenuConfirm(Map);
                        AddToPanelListAndSelect(new ActionPanelTerrainLevelUpCommands(Map, ActivePlayerIndex, ActiveTerrain, AIUpgradeLevel));
                    }
                    break;

                case 1:
                    if (ActionPanelTerrainChange.CanChangeTerrain(Map, ActivePlayer, ActiveTerrain))
                    {
                        SorcererStreetAudio.PlayMenuConfirm(Map);
                        AddToPanelListAndSelect(new ActionPanelTerrainChange(Map, ActivePlayerIndex, ActiveTerrain, AIElement));
                    }
                    else if (ActionPanelTerrainChange.ChangeBlockedByMagic(Map, ActivePlayer, ActiveTerrain))
                    {
                        SorcererStreetAudio.PlayInsufficientMagic(Map);
                    }
                    break;

                case 2:
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    AddToPanelListAndSelect(new ActionPanelCreatureMovement(Map, ActivePlayerIndex, ActiveTerrain, AIDestination));
                    break;

                case 3:
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    OpenCreatureExchange();
                    break;

                case 4:
                    if (HasTerritoryAbility)
                    {
                        SorcererStreetAudio.PlayMenuConfirm(Map);
                        AddToPanelListAndSelect(new ActionPanelUseTerritoryAbility(Map, ActivePlayerIndex, ActiveTerrain, AIAbilityTarget));
                    }
                    else
                    {
                        SorcererStreetAudio.PlayMenuCancel(Map);
                        RemoveFromPanelList(this);
                    }
                    break;

                case 5:
                    SorcererStreetAudio.PlayMenuCancel(Map);
                    RemoveFromPanelList(this);
                    break;
            }
        }

        public void OpenCreatureExchange()
        {
            if (!AllowExchange)
            {
                return;
            }

            List<CreatureCard> ListReplacement = ActionPanelCreatureExchange.GetReplacements(Map, ActivePlayer, ActiveTerrain);
            if (ListReplacement.Count > 0)
            {
                AddToPanelListAndSelect(new ActionPanelCreatureExchange(Map, ActivePlayerIndex, ActiveTerrain, ListReplacement, AIReplacement));
            }
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            ActiveTerrain = Map.ReadTerritory(BR);
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            Map.WriteTerritory(BW, ActiveTerrain);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelTerritoryActions(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;

            int BoxWidth = (int)(456 * Ratio);
            int BoxHeight = (int)(210 * Ratio);
            int InfoBoxX = 1075;
            int InfoBoxY = 108;

            int IconWidth = (int)(32 * Ratio);
            int IconHeight = (int)(32 * Ratio);
            int LineHeight = (int)(33 * Ratio);

            MenuHelper.DrawNamedBox(g, "Menu", new Vector2(InfoBoxX, InfoBoxY), BoxWidth, BoxHeight);

            int CurrentX = InfoBoxX + (int)(40 * Ratio);
            int CurrentY = InfoBoxY + (int)(10 * Ratio);

            g.DrawString(Map.fntMenuText, "What would you like to do?", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
            CurrentX += 50;
            CurrentY += LineHeight;
            if (!ActionPanelTerrainLevelUpCommands.CanUpgrade(ActivePlayer, ActiveTerrain))
            {
                g.DrawString(Map.fntMenuText, "Land Level Up", new Vector2(CurrentX, CurrentY), Color.Gray);
                g.Draw(IconHolder.Icons.sprMenuLimitLand, new Rectangle(CurrentX + (int)(180 * Ratio), CurrentY, IconWidth, IconHeight), Color.White);
            }
            else
            {
                g.DrawString(Map.fntMenuText, "Land Level Up", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
            }
            CurrentY += LineHeight;
            Color TerrainChangeColor = Color.Gray;
            if (ActionPanelTerrainChange.CanChangeTerrain(Map, ActivePlayer, ActiveTerrain))
            {
                TerrainChangeColor = SorcererStreetMap.TextColor;
            }
            g.DrawString(Map.fntMenuText, "Terrain Change", new Vector2(CurrentX, CurrentY), TerrainChangeColor);
            CurrentY += LineHeight;
            g.DrawString(Map.fntMenuText, "Creature Movement", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
            if (ActiveTerrain.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).IsDefensive)
            {
                g.DrawString(Map.fntMenuText, "X", new Vector2(CurrentX + 150, CurrentY), SorcererStreetMap.TextColor);
            }
            CurrentY += LineHeight;
            Color ExchangeColor = Color.Gray;
            if (HasCreatureExchange)
            {
                ExchangeColor = SorcererStreetMap.TextColor;
            }
            g.DrawString(Map.fntMenuText, "Creature Exchange", new Vector2(CurrentX + 10, CurrentY), ExchangeColor);

            if (HasTerritoryAbility)
            {
                CurrentY += LineHeight;
                Color AbilityTextColor = Color.Gray;
                if (ActionPanelUseTerritoryAbility.CanUseTerritoryAbility(Map, ActivePlayer, ActiveTerrain))
                {
                    AbilityTextColor = SorcererStreetMap.TextColor;
                }

                g.DrawString(Map.fntMenuText, "Creature Ability (" + TerritoryAbilityCost + "G)", new Vector2(CurrentX + 10, CurrentY), AbilityTextColor);
            }

            CurrentY += LineHeight;
            g.DrawString(Map.fntMenuText, "Return", new Vector2(CurrentX + 10, CurrentY), SorcererStreetMap.TextColor);

            MenuHelper.DrawFingerIcon(g, new Vector2(InfoBoxX, InfoBoxY + (int)(50 * Ratio) + LineHeight * ActionMenuCursor));

            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            ActionPanelPlayerDefault.DrawLandInformationBottom(g, Map, ActiveTerrain);
        }
    }
}
