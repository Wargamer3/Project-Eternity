using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen.Online;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelAllPlayersSpellConfirm : ActionPanelSpellConfirmation
    {
        private ManualSkill EnchantToAdd;
        private int ActivePlayerIndex;
        private double AITimer;
        private bool Confirmed;

        public ActionPanelAllPlayersSpellConfirm(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill EnchantToAdd, int ActivePlayerIndex, bool AllowSelf)
            : base("All Players Spell Confirm", Map, true, SpellContext)
        {
            this.EnchantToAdd = EnchantToAdd;
            this.ActivePlayerIndex = ActivePlayerIndex;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!Map.ListPlayer[ActivePlayerIndex].IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer >= 0.5)
                {
                    ConfirmSpell();
                }

                return;
            }

            if (ActiveInputManager.InputConfirmPressed())
            {
                if (ActionMenuCursor == 0)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    ConfirmSpell();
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

        private void ConfirmSpell()
        {
            if (Confirmed)
            {
                return;
            }

            Confirmed = true;
            ChooseDiscards();
        }

        protected override void CastSpell(System.Collections.Generic.IReadOnlyList<Card> ListDiscardedCard)
        {
            MapSpellCast SpellCast = new AllPlayersSpellCast(Map, SpellUser, HandSpell, TerritoryAbility, EnchantToAdd, ListDiscardedCard);
            SpellCast.PreparePresentation(EnchantToAdd, null);
            if (!SpellCast.PayCostsAndApplyEffects())
            {
                SpellCast.ShowCastFailure();
                return;
            }

            SpellCast.ContinueTurnAfterSpell();
        }

        private sealed class AllPlayersSpellCast : MapSpellCast
        {
            private readonly SorcererStreetMap Map;
            private readonly ManualSkill Spell;

            public AllPlayersSpellCast(SorcererStreetMap Map, Player SpellUser, SpellCard HandSpell, TerritoryAbilityCast TerritoryAbility, ManualSkill Spell,
                System.Collections.Generic.IReadOnlyList<Card> ListDiscardedCard)
                : base(Map, SpellUser, HandSpell, TerritoryAbility, ListDiscardedCard)
            {
                this.Map = Map;
                this.Spell = Spell;
            }

            protected override bool CanApplySpell()
            {
                foreach (int PlayerIndex in Map.GetOccupiedPlayerIndexes())
                {
                    SpellActivationContext Target = new SpellActivationContext(SpellTargets, Map.ListPlayer[PlayerIndex], null, SpellTargets.Location);
                    if (Map.MeetsSpellRequirements(Spell, Target))
                    {
                        return true;
                    }
                }

                return false;
            }

            protected override void ExecuteSpell()
            {
                foreach (int PlayerIndex in Map.GetOccupiedPlayerIndexes())
                {
                    SpellActivationContext Target = new SpellActivationContext(SpellTargets, Map.ListPlayer[PlayerIndex], null, SpellTargets.Location);
                    if (Map.MeetsSpellRequirements(Spell, Target))
                    {
                        EnchantHelper.ActivateOnPlayer(Map, Map.GlobalSorcererStreetBattleContext, Spell, PlayerIndex, null, Target);
                    }
                }
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelViewMap(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            int BoxWidth = (int)(400 * Ratio);
            int BoxHeight = (int)(134 * Ratio);
            int BoxX = (Constants.Width - BoxWidth) / 2;
            int BoxY = Constants.Height - BoxHeight - (int)(74 * Ratio);
            MenuHelper.DrawBorderlessBox(g, new Vector2(BoxX, BoxY), BoxWidth, BoxHeight);

            g.DrawStringMiddleAligned(Map.fntMenuText, "Use spell on all players?", new Vector2(BoxX + BoxWidth / 2, (int)(BoxY + 16 * Ratio)), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, "Yes", new Vector2(BoxX + BoxWidth / 2, (int)(BoxY + 54 * Ratio)), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, "No", new Vector2(BoxX + BoxWidth / 2, (int)(BoxY + 90 * Ratio)), Color.White);
            MenuHelper.DrawFingerIcon(g, new Vector2(Constants.Width / 2 - 150, (int)(BoxY + 54 * Ratio + ActionMenuCursor * 36 * Ratio)));
        }

        public override string ToString()
        {
            return "Confirm All Players Spell.";
        }
    }
}
