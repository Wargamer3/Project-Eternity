using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelNoTargetSpellConfirm : ActionPanelSpellConfirmation
    {

        private ManualSkill ActiveSpell;
        private Player ActivePlayer;
        private double AITimer;
        public enum CreatureTypes { All, Defensive }

        public ActionPanelNoTargetSpellConfirm(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill ActiveSpell)
            : base("No Target Spell Confirm", Map, true, SpellContext)
        {
            this.ActiveSpell = ActiveSpell;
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
                    if (TerritoryAbility != null)
                    {
                        CancelPanel();
                    }
                    else
                    {
                        RemoveAllSubActionPanels();
                    }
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

        protected override void CastSpell(System.Collections.Generic.IReadOnlyList<Card> ListDiscardedCard)
        {
            MapSpellCast SpellCast = new SingleTargetSpellCast(Map, SpellUser, HandSpell, TerritoryAbility, ActiveSpell, ListDiscardedCard);
            SpellPresentation Presentation = null;
            if (HandSpell != null)
            {
                Presentation = HandSpell.Presentation;
            }
            Presentation = SpellCast.PreparePresentation(ActiveSpell, Presentation);
            if (!Map.IsOnlineClient && !Map.IsServer && Presentation != null)
            {
                AddToPanelListAndSelect(new ActionPanelSpellPresentation(Map, Map.GlobalPlayerContext.ActivePlayer, Presentation.ResolveAssets(), SpellCast));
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
            return new ActionPanelNoTargetSpellConfirm(Map, SpellContext, ActiveSpell);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            int BoxWidth = (int)(400 * Ratio);
            int BoxHeight = (int)(134 * Ratio);
            int BoxX = (Constants.Width - BoxWidth) / 2;
            int BoxY = Constants.Height - BoxHeight - (int)(74 * Ratio);
            MenuHelper.DrawBorderlessBox(g, new Vector2(BoxX, BoxY), BoxWidth, BoxHeight);

            g.DrawStringMiddleAligned(Map.fntMenuText, "Use spell?", new Vector2(BoxX + BoxWidth / 2, (int)(BoxY + 16 * Ratio)), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, "Yes", new Vector2(BoxX + BoxWidth / 2, (int)(BoxY + 54 * Ratio)), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, "No", new Vector2(BoxX + BoxWidth / 2, (int)(BoxY + 90 * Ratio)), Color.White);
            MenuHelper.DrawFingerIcon(g, new Vector2(Constants.Width / 2 - 150, (int)(BoxY + 54 * Ratio + ActionMenuCursor * 36 * Ratio)));
        }

        public override string ToString()
        {
            return "Confirm No Target Spell.";
        }
    }
}
