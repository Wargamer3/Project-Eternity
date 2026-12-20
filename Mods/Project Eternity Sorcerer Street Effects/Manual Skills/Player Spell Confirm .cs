using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelPlayerSpellConfirm : ActionPanelSpellConfirmation
    {
        private ManualSkill EnchantToAdd;
        private readonly SorcererStreetPlayerTargetType SpellTarget;
        private int ActivePlayerIndex;

        private Player ActivePlayer;
        private double AITimer;

        public ActionPanelPlayerSpellConfirm(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill EnchantToAdd, SorcererStreetPlayerTargetType SpellTarget, int ActivePlayerIndex)
            : base("Confirm Player Spell", Map, true, SpellContext)
        {
            this.EnchantToAdd = EnchantToAdd;
            this.SpellTarget = SpellTarget;
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[Map.ActivePlayerIndex];
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!ActivePlayer.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer >= 1)
                {
                    ChooseDiscards();
                }

                return;
            }

            if (ActiveInputManager.InputConfirmPressed())
            {
                if (ActionMenuCursor == 0)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    ChooseDiscards();
                }
                else if (ActionMenuCursor == 1)
                {
                    SorcererStreetAudio.PlayMenuCancel(Map);
                    RemoveAllSubActionPanels();
                }
            }
            else if (ActiveInputManager.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                ++ActionMenuCursor;
                if (ActionMenuCursor > 1)
                {
                    ActionMenuCursor = 0;
                }

                if (Map.OnlineClient != null)
                {
                    Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
                }
            }
            else if (ActiveInputManager.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                --ActionMenuCursor;
                if (ActionMenuCursor < 0)
                {
                    ActionMenuCursor = 1;
                }

                if (Map.OnlineClient != null)
                {
                    Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
                }
            }
        }

        public override void CastSpell(System.Collections.Generic.IReadOnlyList<Card> ListDiscardedCard)
        {
            SpellActivationContext TargetSpellContext = new SpellActivationContext(SpellContext);
            TargetSpellContext.Target = Map.ListPlayer[ActivePlayerIndex];
            MapSpellCast SpellCast = new PlayerSpellCast(Map, SpellTarget, EnchantToAdd, TargetSpellContext, ListDiscardedCard);
            SpellCast.MakeEffectChoices(EnchantToAdd);
            SpellAnimationSettings AnimationSettings = SpellCast.GetAnimationSettings();
            if (!Map.IsOnlineClient && !Map.IsServer && AnimationSettings != null)
            {
                AddToPanelListAndSelect(new ActionPanelSpellOpeningPhase(Map, new SpellAnimationContent(Map, Map.ListPlayer[ActivePlayerIndex], AnimationSettings.ResolveAssets(), SpellCast)));
                return;
            }

            if (!SpellCast.PayCostsAndApplyEffects())
            {
                SpellCast.ShowCastFailure();
                return;
            }

            SpellCast.ContinueTurnAfterSpell();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelPlayerSpellConfirm(Map, SpellContext, EnchantToAdd, SpellTarget, ActivePlayerIndex);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawConfirmationWindow(g, Map.fntMenuText, "Is this correct?", ActionMenuCursor);
        }

        public override string ToString()
        {
            return "Confirm Spell.";
        }
    }
}
