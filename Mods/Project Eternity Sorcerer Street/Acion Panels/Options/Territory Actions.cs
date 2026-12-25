using System;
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
        private bool RefusesCommands;//The creature is fatigued
        private int AIMenuIndex = -1;
        private TerrainSorcererStreet AIDestination;
        private int AIUpgradeLevel;
        private string AIElement = "";
        private CreatureCard AIReplacement;
        private SpellActivationContext AISelectedSpellContext;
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

        public void SetAITerritoryAbility(SpellActivationContext AISelectedSpellContext)
        {
            SetAITerritoryAction(4, null, 0, "", null, AISelectedSpellContext);
        }

        public void SetAITerritoryAction(int MenuIndex, TerrainSorcererStreet Destination, int UpgradeLevel, string Element, CreatureCard Replacement, SpellActivationContext AISelectedSpellContext)
        {
            AIMenuIndex = MenuIndex;
            AIDestination = Destination;
            AIUpgradeLevel = UpgradeLevel;
            AIElement = Element;
            AIReplacement = Replacement;
            this.AISelectedSpellContext = AISelectedSpellContext;
        }

        public override void OnSelect()
        {
            HasTerritoryAbility = ActionPanelUseTerritoryAbility.HasTerritoryAbility(Map, ActivePlayer, ActiveTerrain);
            if (HasTerritoryAbility)
            {
                TerritoryAbilityCost = ActionPanelUseTerritoryAbility.GetTerritoryAbilityCost(ActiveTerrain);
            }
            //An immediate creature gets its command even when its placement fatigued it.
            RefusesCommands = AllowExchange && ActiveTerrain.DefendingCreature.IsFatigued;
            HasCreatureExchange = AllowExchange && !RefusesCommands && ActionPanelCreatureExchange.GetReplacements(Map, ActivePlayer, ActiveTerrain).Count > 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (AIMenuIndex >= 0 && ActivePlayer.IsAIControlled())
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

            if (AICommandSent && ActivePlayer.IsAIControlled())
            {
                RemoveFromPanelList(this);
                return;
            }

            int LastActionMenuIndex = GetReturnMenuIndex();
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

        private int GetReturnMenuIndex()
        {
            if (HasTerritoryAbility)
            {
                return 5;
            }

            return 4;
        }

        private void ChooseMenuEntry()
        {
            if (RefusesCommands && ActionMenuCursor != GetReturnMenuIndex())
            {
                return;
            }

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
                        AddToPanelListAndSelect(new ActionPanelUseTerritoryAbility(Map, ActivePlayerIndex, ActiveTerrain, AISelectedSpellContext));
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

            if (ActionPanelCreatureExchange.GetReplacements(Map, ActivePlayer, ActiveTerrain).Count > 0)
            {
                AddToPanelListAndSelect(new ActionPanelCreatureExchange(Map, ActivePlayerIndex, ActiveTerrain, AIReplacement));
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
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            ActionPanelPlayerDefault.DrawLandInformationBottom(g, Map, ActiveTerrain);

            float Ratio = Constants.Height / 720f;
            float WindowX = 691 * Ratio;
            float WindowY = 52 * Ratio;
            float RowX = WindowX + 70 * Ratio;
            float LimitIconX = WindowX + 440 * Ratio;
            int ReturnRowY = 204;
            if (HasTerritoryAbility)
            {
                ReturnRowY += 36;
            }

            MenuHelper.DrawNamedBox(g, "Menu", new Vector2(WindowX, WindowY), Convert.ToInt32(493 * Ratio), Convert.ToInt32((ReturnRowY + 53) * Ratio));
            string Question = "What would you like to do?";
            if (RefusesCommands)
            {
                Question = "This creature is fatigued.";
            }
            g.DrawString(Map.fntMenuText, Question, new Vector2(WindowX + 40 * Ratio, WindowY + 24 * Ratio), SorcererStreetMap.TextColor);

            Color LevelUpColor = SorcererStreetMap.TextColor;
            if (RefusesCommands || !ActionPanelTerrainLevelUpCommands.CanUpgrade(ActivePlayer, ActiveTerrain))
            {
                LevelUpColor = Color.Gray;
                MenuHelper.DrawIcon(g, IconHolder.Icons.sprMenuLimitLand, new Vector2(LimitIconX, WindowY + 59 * Ratio));
            }
            g.DrawString(Map.fntMenuText, "Land Level Up", new Vector2(RowX, WindowY + 60 * Ratio), LevelUpColor);

            Color TerrainChangeColor = Color.Gray;
            if (!RefusesCommands && ActionPanelTerrainChange.CanChangeTerrain(Map, ActivePlayer, ActiveTerrain))
            {
                TerrainChangeColor = SorcererStreetMap.TextColor;
            }
            g.DrawString(Map.fntMenuText, "Terrain Change", new Vector2(RowX, WindowY + 96 * Ratio), TerrainChangeColor);

            Color MovementColor = SorcererStreetMap.TextColor;
            if (RefusesCommands)
            {
                MovementColor = Color.Gray;
            }
            g.DrawString(Map.fntMenuText, "Creature Movement", new Vector2(RowX, WindowY + 132 * Ratio), MovementColor);
            if (!ActiveTerrain.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).CanMove())
            {
                g.DrawString(Map.fntMenuText, "X", new Vector2(LimitIconX + 8 * Ratio, WindowY + 132 * Ratio), SorcererStreetMap.TextColor);
            }

            Color ExchangeColor = Color.Gray;
            if (HasCreatureExchange)
            {
                ExchangeColor = SorcererStreetMap.TextColor;
            }
            g.DrawString(Map.fntMenuText, "Creature Exchange", new Vector2(RowX, WindowY + 168 * Ratio), ExchangeColor);

            if (HasTerritoryAbility)
            {
                Color AbilityTextColor = Color.Gray;
                if (!RefusesCommands && ActionPanelUseTerritoryAbility.CanUseTerritoryAbility(Map, ActivePlayer, ActiveTerrain))
                {
                    AbilityTextColor = SorcererStreetMap.TextColor;
                }

                g.DrawString(Map.fntMenuText, "Creature Ability", new Vector2(RowX, WindowY + 204 * Ratio), AbilityTextColor);
                MenuHelper.DrawIcon(g, Map.Symbols.sprMenuG, new Vector2(WindowX + 325 * Ratio, WindowY + 203 * Ratio));
                g.DrawString(Map.fntMenuText, TerritoryAbilityCost.ToString(), new Vector2(WindowX + 346 * Ratio, WindowY + 204 * Ratio), AbilityTextColor);
            }

            g.DrawString(Map.fntMenuText, "Return", new Vector2(RowX, WindowY + ReturnRowY * Ratio), SorcererStreetMap.TextColor);
            MenuHelper.DrawFingerIcon(g, new Vector2(WindowX - 26 * Ratio, WindowY + (60 + 36 * ActionMenuCursor) * Ratio), Ratio);
        }
    }
}
