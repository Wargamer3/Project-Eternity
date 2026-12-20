using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ShrineEventMenu : ActionPanelSpellChoice
    {
        private readonly int ActivePlayerIndex;
        private readonly ShrineEvent ActiveEvent;
        private readonly bool PlayOracleAnimation;
        private readonly int ActivePlayerControllerIndex;
        private bool OpeningChimePlayed;
        private int OpeningRumbleStep = BoardRumble.EndStep;
        private double OpeningRumbleSeconds;

        public ShrineEventMenu(SorcererStreetMap Map, int ActivePlayerIndex, ShrineEvent ActiveEvent, bool PlayOracleAnimation)
            : base(Map, Map.ListPlayer[ActivePlayerIndex], ActiveEvent.Name, 1, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ActiveEvent = ActiveEvent;
            this.PlayOracleAnimation = PlayOracleAnimation;
            ActivePlayerControllerIndex = Map.ListPlayer[ActivePlayerIndex].GetLocalControllerIndex();
            _ActiveInputManager = Map.ListPlayer[ActivePlayerIndex].InputManager;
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
            List<Enchant> ListPreviousEnchant = new List<Enchant>(Map.ListPlayer.Count);
            foreach (Player BoardPlayer in Map.ListPlayer)
            {
                ListPreviousEnchant.Add(BoardPlayer.Enchant);
            }

            SorcererStreetBattleContext GlobalContext = Map.GlobalSorcererStreetBattleContext;
            GlobalContext.ListActivatedEffect.Clear();
            ShrineEventDraw.InitializeVisitorContext(Map, ActivePlayerIndex);
            ActiveEvent.ActivateOnShrine();

            List<Player> ListAffectedPlayer = new List<Player>();
            foreach (SorcererStreetEffect ActivatedEffect in GlobalContext.ListActivatedEffect)
            {
                Player AffectedPlayer = ActivatedEffect.GetSelfPlayer();
                if (!ListAffectedPlayer.Contains(AffectedPlayer))
                {
                    ListAffectedPlayer.Add(AffectedPlayer);
                }
            }

            GlobalContext.ListActivatedEffect.Clear();
            if (ListAffectedPlayer.Count == 0)
            {
                ListAffectedPlayer.Add(Map.ListPlayer[ActivePlayerIndex]);
            }

            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                Player EnchantedPlayer = Map.ListPlayer[P];
                if (EnchantedPlayer.Enchant != null && EnchantedPlayer.Enchant != ListPreviousEnchant[P])
                {
                    EnchantHelper.StartPlayerEnchantLifetimes(EnchantedPlayer, P);
                    EnchantHelper.ReapplyPlayerEnchant(Map, EnchantedPlayer);
                }
            }

            bool ShowResults = Map.Content != null && !Map.IsServer;
            List<ShrineResult> ListResult = new List<ShrineResult>();
            foreach (BaseAutomaticSkill ActiveSkill in ActiveEvent.ListActiveSkill)
            {
                if (ActiveSkill.Description.Length > 0)
                {
                    foreach (Player AffectedPlayer in ListAffectedPlayer)
                    {
                        ListResult.Add(new ShrineResult(AffectedPlayer, AffectedPlayer.Name + "\n" + ActiveSkill.Description));
                    }
                }
            }
            if (ShowResults && ListResult.Count > 0)
            {
                AddToPanelListAndSelect(new ShrineResultPanel(Map, ActivePlayerIndex, ListResult, 0));
                return;
            }

            if (Map.HasPendingArrival)
            {
                AddToPanelListAndSelect(ActionPanelSpellLanding.CreateArrival(Map));
            }
            else if (!ListActionMenuChoice.HasMainPanel)
            {
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }

        protected override ActionPanel Copy()
        {
            return new ShrineEventMenu(Map, ActivePlayerIndex, ActiveEvent, PlayOracleAnimation);
        }
    }
}
