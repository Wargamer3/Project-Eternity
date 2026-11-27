using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelAllCreatureInAreaSpellConfirm : ActionPanelSpellConfirmation
    {
        private ManualSkill EnchantToAdd;
        private readonly List<TerrainSorcererStreet> ListAffectedTerritory;
        private int ActivePlayerIndex;
        private double AITimer;
        private bool Confirmed;

        public ActionPanelAllCreatureInAreaSpellConfirm(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill EnchantToAdd, List<TerrainSorcererStreet> ListAffectedTerritory, int ActivePlayerIndex)
            : base("All Creatures In Area Spell Confirm", Map, true, SpellContext)
        {
            this.EnchantToAdd = EnchantToAdd;
            this.ListAffectedTerritory = ListAffectedTerritory;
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
                    SpellContext.Source.CancelConfirmation(this);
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

        public override void CastSpell(IReadOnlyList<Card> ListDiscardedCard)
        {
            MapSpellCast SpellCast = new CreatureGroupSpellCast(Map, EnchantToAdd, SpellContext, ListAffectedTerritory, ListDiscardedCard);
            SpellCast.MakeEffectChoices(EnchantToAdd);
            SpellAnimationSettings AnimationSettings = SpellCast.GetAnimationSettings();
            if (!Map.IsOnlineClient && !Map.IsServer && AnimationSettings != null)
            {
                List<TerrainSorcererStreet> ListTargetTerritory = ListAffectedTerritory;
                if (ListTargetTerritory.Count > 0)
                {
                    AddToPanelListAndSelect(new ActionPanelSpellOpeningPhase(Map, new SpellAnimationContent(Map, AnimationSettings.ResolveAssets(), SpellCast, ListTargetTerritory)));
                    return;
                }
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
            return new ActionPanelAllCreatureInAreaSpellConfirm(Map, SpellContext, EnchantToAdd, ListAffectedTerritory, ActivePlayerIndex);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            int BoxWidth = (int)(400 * Ratio);
            int BoxHeight = (int)(134 * Ratio);
            int BoxX = (Constants.Width - BoxWidth) / 2;
            int BoxY = Constants.Height - BoxHeight - (int)(74 * Ratio);
            MenuHelper.DrawBorderlessBox(g, new Vector2(BoxX, BoxY), BoxWidth, BoxHeight);

            g.DrawStringMiddleAligned(Map.fntMenuText, "Use spell on all creatures?", new Vector2(BoxX + BoxWidth / 2, (int)(BoxY + 16 * Ratio)), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, "Yes", new Vector2(BoxX + BoxWidth / 2, (int)(BoxY + 54 * Ratio)), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, "No", new Vector2(BoxX + BoxWidth / 2, (int)(BoxY + 90 * Ratio)), Color.White);
            MenuHelper.DrawFingerIcon(g, new Vector2(Constants.Width / 2 - 150, (int)(BoxY + 54 * Ratio + ActionMenuCursor * 36 * Ratio)));
        }

        public override string ToString()
        {
            return "Confirm All Creatures Spell.";
        }
    }
}
