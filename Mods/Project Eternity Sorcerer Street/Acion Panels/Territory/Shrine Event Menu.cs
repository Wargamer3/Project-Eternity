using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ShrineEventMenu : ActionPanelSpellChoice
    {
        // Long enough for the other players to read the event of a computer player.
        private const double AIReadingSeconds = 2.5;

        private readonly int ActivePlayerIndex;
        private readonly ShrineEvent ActiveEvent;
        private readonly bool PlayOracleAnimation;
        private readonly int ActivePlayerControllerIndex;
        private readonly SystemMessage EventName;
        private readonly SystemMessage EventDescription;
        private bool OpeningChimePlayed;
        private int OpeningRumbleStep = BoardRumble.EndStep;
        private double OpeningRumbleSeconds;

        public ShrineEventMenu(SorcererStreetMap Map, int ActivePlayerIndex, ShrineEvent ActiveEvent, bool PlayOracleAnimation)
            : base(Map, Map.ListPlayer[ActivePlayerIndex], ActiveEvent.Name, 1, false, AIReadingSeconds)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ActiveEvent = ActiveEvent;
            this.PlayOracleAnimation = PlayOracleAnimation;
            ActivePlayerControllerIndex = Map.ListPlayer[ActivePlayerIndex].GetLocalControllerIndex();
            _ActiveInputManager = Map.ListPlayer[ActivePlayerIndex].InputManager;
            EventName = new SystemMessage(ActiveEvent.Name, Map.Symbols);
            EventDescription = new SystemMessage(ActiveEvent.Description, Map.Symbols);
        }

        public override void OnSelect()
        {
            if (PlayOracleAnimation && !OpeningChimePlayed)
            {
                OpeningChimePlayed = true;
                SorcererStreetAudio.PlayShrineOpening(Map, ActiveEvent.HasOminousOpening);
                if (ActivePlayerControllerIndex >= 0)
                {
                    OpeningRumbleStep = 0;
                    BoardRumble.SetController(ActivePlayerControllerIndex, OpeningRumbleStep);
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (OpeningRumbleStep < BoardRumble.EndStep)
            {
                OpeningRumbleSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                int Step = BoardRumble.GetStep(OpeningRumbleSeconds);
                if (Step != OpeningRumbleStep)
                {
                    OpeningRumbleStep = Step;
                    BoardRumble.SetController(ActivePlayerControllerIndex, OpeningRumbleStep);
                }
                if (OpeningRumbleStep < BoardRumble.EndStep)
                {
                    return;
                }
            }
            base.DoUpdate(gameTime);
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            return "Continue";
        }

        protected override void Choose(int ChoiceIndex)
        {
            if (OpeningRumbleStep < BoardRumble.EndStep)
            {
                OpeningRumbleStep = BoardRumble.EndStep;
                BoardRumble.SetController(ActivePlayerControllerIndex, OpeningRumbleStep);
            }

            if (PlayOracleAnimation && Map.Content != null && !Map.IsServer)
            {
                AddToPanelListAndSelect(new ActionPanelShrineEventAnimation(Map, ActivePlayerIndex, this, ActiveEvent.OracleAnimationPath));
            }
            else
            {
                ApplyEvent();
            }
        }

        public void ApplyEvent()
        {
            ShrineEventOutcome Outcome = new ShrineEventOutcome(Map);
            List<Enchant> ListPreviousEnchant = new List<Enchant>(Map.ListPlayer.Count);
            foreach (Player BoardPlayer in Map.ListPlayer)
            {
                ListPreviousEnchant.Add(BoardPlayer.Enchant);
            }

            SorcererStreetBattleContext GlobalContext = Map.GlobalSorcererStreetBattleContext;
            GlobalContext.ListActivatedEffect.Clear();
            ShrineEventDraw.InitializeVisitorContext(Map, ActivePlayerIndex);
            ActiveEvent.ActivateOnShrine();

            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                Player EnchantedPlayer = Map.ListPlayer[P];
                if (EnchantedPlayer.Enchant != null && EnchantedPlayer.Enchant != ListPreviousEnchant[P])
                {
                    EnchantedPlayer.Enchant.SourceName = ActiveEvent.Name;
                    EnchantedPlayer.Enchant.SourceDescription = ActiveEvent.Description;
                    EnchantHelper.StartEnchantLifetimes(EnchantedPlayer.Enchant, P);
                    EnchantHelper.ReapplyPlayerEnchant(Map, EnchantedPlayer);
                }
            }

            if (Map.Content != null && !Map.IsServer)
            {
                List<ShrineResult> ListResult = Outcome.GetListResult(ActiveEvent, GlobalContext.ListActivatedEffect, Map.ListPlayer[ActivePlayerIndex]);
                GlobalContext.ListActivatedEffect.Clear();
                if (ListResult.Count > 0)
                {
                    AddToPanelListAndSelect(new ShrineResultPanel(Map, ActivePlayerIndex, ListResult, 0));
                    return;
                }
            }

            GlobalContext.ListActivatedEffect.Clear();

            if (Map.HasPendingArrival)
            {
                AddToPanelListAndSelect(ActionPanelSpellLanding.CreateArrival(Map));
            }
            else if (!ListActionMenuChoice.HasMainPanel)
            {
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float CenterX = Constants.Width / 2f;
            float CenterY = 457 * Ratio;
            int WindowWidth = (int)(908 * Ratio);
            int WindowHeight = (int)(186 * Ratio);
            MenuHelper.DrawBox(g, new Vector2(CenterX - WindowWidth / 2, CenterY - WindowHeight / 2), WindowWidth, WindowHeight);
            EventName.DrawText(g, Map.fntMenuText, new Vector2(CenterX, CenterY - 54 * Ratio));
            EventDescription.DrawText(g, Map.fntMenuText, new Vector2(CenterX, CenterY + 36 * Ratio));
        }

        protected override ActionPanel Copy()
        {
            return new ShrineEventMenu(Map, ActivePlayerIndex, ActiveEvent, PlayOracleAnimation);
        }
    }
}
