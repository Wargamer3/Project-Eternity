using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelLandChainUpdate : ActionPanelSorcererStreet
    {
        private const string PanelName = "LandChainUpdate";
        private const double AIMessageSeconds = 1.5;

        private readonly List<SystemMessage> ListAnnouncement;
        private int ShownMessageIndex;
        private double MessageSeconds;

        public ActionPanelLandChainUpdate(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            this.Map = Map;
            ListAnnouncement = new List<SystemMessage>();
        }

        public override void OnSelect()
        {
            ListAnnouncement.Clear();
            ShownMessageIndex = 0;
            MessageSeconds = 0;
            foreach (Player AnnouncedPlayer in Map.ListPlayer)
            {
                foreach (Area ChainArea in Map.ListArea)
                {
                    foreach (ElementalAffinity Element in SymbolMarket.Elements)
                    {
                        AddChainMessage(AnnouncedPlayer, ChainArea, Element);
                    }
                }
            }

            foreach (Area MarketArea in Map.ListArea)
            {
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    AddSymbolValueMessage(MarketArea, Element);
                }
            }
        }

        private void AddChainMessage(Player AnnouncedPlayer, Area ChainArea, ElementalAffinity Element)
        {
            int ChainLevel = Map.GetTeamChainLevel(ChainArea, AnnouncedPlayer.TeamIndex, Element);
            int AnnouncedChainLevel = AnnouncedPlayer.GetAnnouncedChainLevel(ChainArea, Element);
            if (ChainLevel == AnnouncedChainLevel)
            {
                return;
            }

            AnnouncedPlayer.SetAnnouncedChainLevel(ChainArea, Element, ChainLevel);
            string ChainResult;
            if (ChainLevel < 2 && AnnouncedChainLevel > 1)
            {
                ChainResult = "chain lost";
            }
            else if (ChainLevel > 1 && ChainLevel < AnnouncedChainLevel)
            {
                ChainResult = "chain fell to " + ChainLevel;
            }
            else if (ChainLevel > 1)
            {
                ChainResult = "achieved chain " + ChainLevel;
            }
            else
            {
                return;
            }

            SystemMessage ChainMessage = new SystemMessage();
            ChainMessage.AddLine(AnnouncedPlayer.Name + "'s");
            ChainMessage.AddLine(GetElementIcon(Element), ChainArea.Name);
            ChainMessage.AddLine(ChainResult);
            ListAnnouncement.Add(ChainMessage);
        }

        private void AddSymbolValueMessage(Area MarketArea, ElementalAffinity Element)
        {
            SymbolMarket Market = Map.SymbolEconomy.GetMarket(MarketArea);
            int SymbolPrice = Market.GetPrice(Element);
            int AnnouncedSymbolPrice = Market.GetAnnouncedPrice(Element);
            bool HoldingChanged = false;
            foreach (Player SymbolOwner in Map.ListPlayer)
            {
                int OwnedSymbolCount = SymbolOwner.GetOwnedSymbols(MarketArea, Element);
                if (OwnedSymbolCount != SymbolOwner.GetAnnouncedOwnedSymbols(MarketArea, Element))
                {
                    HoldingChanged = true;
                    SymbolOwner.SetAnnouncedOwnedSymbols(MarketArea, Element, OwnedSymbolCount);
                }
            }

            if (SymbolPrice == AnnouncedSymbolPrice && !HoldingChanged)
            {
                return;
            }

            Market.SetAnnouncedPrice(Element, SymbolPrice);
            SystemMessage SymbolValueMessage = new SystemMessage();
            SymbolValueMessage.AddLine("Symbol value change:");
            SymbolValueMessage.AddLine(GetElementIcon(Element), MarketArea.Name);
            SymbolValueMessage.AddLine(AnnouncedSymbolPrice + " -> " + SymbolPrice);
            ListAnnouncement.Add(SymbolValueMessage);
        }

        private Texture2D GetElementIcon(ElementalAffinity Element)
        {
            switch (Element)
            {
                case ElementalAffinity.Fire:
                    return Map.Symbols.sprElementFire;

                case ElementalAffinity.Water:
                    return Map.Symbols.sprElementWater;

                case ElementalAffinity.Earth:
                    return Map.Symbols.sprElementEarth;

                default:
                    return Map.Symbols.sprElementAir;
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ShownMessageIndex < ListAnnouncement.Count)
            {
                MessageSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                bool MessageAccepted = MessageSeconds >= AIMessageSeconds;
                if (Map.ListPlayer[Map.ActivePlayerIndex].IsPlayerControlled)
                {
                    MessageAccepted = InputHelper.InputConfirmPressed();
                    if (MessageAccepted)
                    {
                        SorcererStreetAudio.PlayMenuConfirm(Map);
                    }
                }

                if (MessageAccepted)
                {
                    ShownMessageIndex++;
                    MessageSeconds = 0;
                }

                return;
            }

            RemoveFromPanelList(this);
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            OnSelect();
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelLandChainUpdate(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (ShownMessageIndex < ListAnnouncement.Count)
            {
                ListAnnouncement[ShownMessageIndex].Draw(g, Map.fntMenuText);
            }
        }
    }
}
