using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelCreatureSpellConfirm : ActionPanelSpellConfirmation
    {
        private ManualSkill EnchantToAdd;
        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private TerrainSorcererStreet TargetTerrain;
        private double AITimer;

        public ActionPanelCreatureSpellConfirm(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill EnchantToAdd, int ActivePlayerIndex, int ActiveCreatureIndex)
            : base("Confirm Creature Spell", Map, true, SpellContext)
        {
            this.EnchantToAdd = EnchantToAdd;
            this.ActivePlayerIndex = ActivePlayerIndex;

            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            TargetTerrain = ActivePlayer.ListSummonedCreature[ActiveCreatureIndex];
        }

        public ActionPanelCreatureSpellConfirm(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill Spell, TerrainSorcererStreet Target)
            : base("Confirm Creature Spell", Map, true, SpellContext)
        {
            EnchantToAdd = Spell;
            TargetTerrain = Target;
            ActivePlayer = Target.PlayerOwner;
            if (ActivePlayer == null)
            {
                ActivePlayer = SpellUser;
            }

            ActivePlayerIndex = Map.ListPlayer.IndexOf(ActivePlayer);
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!SpellUser.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer >= 0.5)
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

        public override void CastSpell(System.Collections.Generic.IReadOnlyList<Card> ListDiscardedCard)
        {
            SpellActivationContext TargetSpellContext = new SpellActivationContext(SpellContext);
            TargetSpellContext.Target = ActivePlayer;
            TargetSpellContext.Location = SpellActivationContext.CardLocations.Hand;
            TargetSpellContext.Terrain = TargetTerrain;
            MapSpellCast SpellCast = new CreatureSpellCast(Map, EnchantToAdd, TargetSpellContext, ListDiscardedCard);
            SpellCast.MakeEffectChoices(EnchantToAdd);
            SpellAnimationSettings AnimationSettings = SpellCast.GetAnimationSettings();
            if (!Map.IsOnlineClient && !Map.IsServer && AnimationSettings != null)
            {
                AddToPanelListAndSelect(new ActionPanelSpellOpeningPhase(Map, new SpellAnimationContent(Map, TargetTerrain, AnimationSettings.ResolveAssets(), SpellCast)));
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
            return new ActionPanelCreatureSpellConfirm(Map, SpellContext, EnchantToAdd, TargetTerrain);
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
