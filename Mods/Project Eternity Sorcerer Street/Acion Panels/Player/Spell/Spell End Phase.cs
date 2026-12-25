using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSpellEndPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "Spell End";

        private readonly SpellActivationContext SpellContext;
        private readonly SpellCastFollowUp FollowUp;
        private readonly SpellSource Source;

        public ActionPanelSpellEndPhase(SorcererStreetMap Map, SpellActivationContext SpellContext)
            : base(PanelName, Map, false)
        {
            this.SpellContext = SpellContext;
            FollowUp = SpellContext.FollowUp;
            Source = SpellContext.Source;
        }

        public override void OnSelect()
        {
            ActionPanel Root = Map.ListActionMenuChoice.GetMainPanel();
            Map.ListActionMenuChoice.Set(new ActionPanel[] { Root, this });

            ShowNextEffectChoiceOrEndSpell();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            ShowNextEffectChoiceOrEndSpell();
        }

        private void ShowNextEffectChoiceOrEndSpell()
        {
            Source.RestoreTargetCamera();

            if (FollowUp.ListEffectChoice.Count > 0)
            {
                int LastEffectChoiceIndex = FollowUp.ListEffectChoice.Count - 1;
                ActionPanelSpellChoice NextEffectChoice = FollowUp.ListEffectChoice[LastEffectChoiceIndex];
                FollowUp.ListEffectChoice.RemoveAt(LastEffectChoiceIndex);
                AddToPanelListAndSelect(NextEffectChoice);
                return;
            }

            EndSpell();
        }

        private void EndSpell()
        {
            ActionPanel Root = Map.ListActionMenuChoice.GetMainPanel();
            FollowUp.SpellEnded = true;
            bool ActivePlayerArrives = Map.HasPendingArrival;

            if (ActivePlayerArrives)
            {
                Map.ListActionMenuChoice.Set(new ActionPanel[0]);
            }
            else
            {
                Map.ListActionMenuChoice.Set(new ActionPanel[] { Root });
                ResumeCardSelection(Root);
            }

            Source.EndTurnAction(Map);

            if (ActivePlayerArrives)
            {
                Map.ListActionMenuChoice.Add(ActionPanelSpellLanding.CreateArrival(Map));
            }

            foreach (ActionPanel PanelAfterSpell in FollowUp.ListPanelAfterSpell)
            {
                Map.ListActionMenuChoice.Add(PanelAfterSpell);
            }

            AddHandLimitDiscards();
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelLandChainUpdate(Map));

            for (int R = FollowUp.ListReturnAnimation.Count - 1; R >= 0; R--)
            {
                Map.ListActionMenuChoice.Add(FollowUp.ListReturnAnimation[R]);
            }

            if (FollowUp.EndMessage != null)
            {
                Map.ListActionMenuChoice.Add(FollowUp.EndMessage);
            }
        }

        private void ResumeCardSelection(ActionPanel Root)
        {
            if (Root is ActionPanelSpellCardSelectionPhase CardSelection)
            {
                if (Source.AllowsAnotherCast && Map.ListPlayer[Map.ActivePlayerIndex].ListCardInHand.Count > 0)
                {
                    SorcererStreetAudio.PlayCastAgain(Map);
                    CardSelection.ResumeAfterCast();
                }
                else
                {
                    CardSelection.PrepareToRollDice();
                }
            }
        }

        private void AddHandLimitDiscards()
        {
            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                Player HandOwner = Map.ListPlayer[P];
                if (HandOwner.Inventory != null && HandOwner.ListCardInHand.Count > 6)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelDiscardCardPhase(Map, P, 6));
                }
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellEndPhase(Map, SpellContext);
        }
    }
}
