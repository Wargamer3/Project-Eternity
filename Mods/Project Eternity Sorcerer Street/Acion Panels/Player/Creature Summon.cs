using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelCreatureSummon : ActionPanelSorcererStreet
    {
        private const string PanelName = "CreatureSummon";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private CreatureCard SelectedCard;
        private List<Card> ListCardToSacrifice;

        public ActionPanelCreatureSummon(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            ListCardToSacrifice = new List<Card>();
        }

        public ActionPanelCreatureSummon(SorcererStreetMap Map, int ActivePlayerIndex, CreatureCard SelectedCard, List<Card> ListCardToSacrifice)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.SelectedCard = SelectedCard;
            this.ListCardToSacrifice = ListCardToSacrifice;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
            SorcererStreetAudio.PlaySummon(Map, SelectedCard);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            PlaceCreature();

            if (SelectedCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Immediate)
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false, Map.GetTerrain(ActivePlayer.GamePiece.Position)));
            }
            else
            {
                Map.EndPlayerPhase();
            }
        }

        private void PlaceCreature()
        {
            TerrainSorcererStreet ActiveTerrain = Map.GetTerrain(ActivePlayer.GamePiece.Position);

            Map.PayCreatureSummon(ActivePlayer, SelectedCard, ActiveTerrain, ListCardToSacrifice);
            ActiveTerrain.DefendingCreature = SelectedCard;
            ActiveTerrain.PlayerOwner = ActivePlayer;


            Map.DicTeam[ActivePlayer.TeamIndex].IncreaseChainLevels(ActiveTerrain.TerrainTypeIndex);

            Map.ListSummonedCreature.Add(ActiveTerrain);
            ActivePlayer.ListSummonedCreature.Add(ActiveTerrain);

            Map.OnCreatureSummon(SelectedCard, ActiveTerrain);
            Map.RefreshLandBorders();

            Map.UpdateTotalMagic();
            Map.LayerManager.TogglePreview(true);
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            string CardType = BR.ReadString();
            string CardPath = BR.ReadString();
            foreach (Card ActiveCard in ActivePlayer.ListCardInHand)
            {
                if (ActiveCard.CardType == CardType && ActiveCard.Path == CardPath)
                {
                    SelectedCard = (CreatureCard)ActiveCard;
                    break;
                }
            }

            PlaceCreature();
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendString(SelectedCard.CardType);
            BW.AppendString(SelectedCard.Path);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCreatureSummon(Map);
        }

        //Do creature spawn animation
        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
