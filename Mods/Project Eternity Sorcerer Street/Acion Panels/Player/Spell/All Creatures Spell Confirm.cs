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
    public class ActionPanelAllCreatureSpellConfirm : ActionPanelSpellConfirmation
    {

        private ManualSkill EnchantToAdd;
        private int ActivePlayerIndex;

        private ActionPanelAllCreatureSpellConfirm.CreatureTypes CreatureType;
        private double AITimer;
        private bool Confirmed;
        public enum CreatureTypes { All, Defensive, Own }

        public ActionPanelAllCreatureSpellConfirm(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill EnchantToAdd, int ActivePlayerIndex,
            ActionPanelAllCreatureSpellConfirm.CreatureTypes CreatureType)
            : base("All Creatures Spell Confirm", Map, true, SpellContext)
        {
            this.EnchantToAdd = EnchantToAdd;
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.CreatureType = CreatureType;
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

        protected override void CastSpell(IReadOnlyList<Card> ListDiscardedCard)
        {
            MapSpellCast SpellCast = new AllCreaturesSpellCast(Map, SpellUser, HandSpell, TerritoryAbility, EnchantToAdd, CreatureType, ListDiscardedCard);
            SpellCast.PreparePresentation(EnchantToAdd, null);
            if (!SpellCast.PayCostsAndApplyEffects())
            {
                SpellCast.ShowCastFailure();
                return;
            }

            SpellCast.ContinueTurnAfterSpell();
        }

        private sealed class AllCreaturesSpellCast : MapSpellCast
        {
            private readonly SorcererStreetMap Map;
            private readonly ManualSkill Spell;
            private readonly CreatureTypes CreatureType;

            public AllCreaturesSpellCast(SorcererStreetMap Map, Player SpellUser, SpellCard HandSpell, TerritoryAbilityCast TerritoryAbility, ManualSkill Spell, CreatureTypes CreatureType,
                IReadOnlyList<Card> ListDiscardedCard)
                : base(Map, SpellUser, HandSpell, TerritoryAbility, ListDiscardedCard)
            {
                this.Map = Map;
                this.Spell = Spell;
                this.CreatureType = CreatureType;
            }

            protected override bool CanApplySpell()
            {
                if (Spell.ListRequirement == null || Spell.ListRequirement.Count == 0)
                {
                    return true;
                }

                foreach (TerrainSorcererStreet TargetTerritory in Map.ListSummonedCreature)
                {
                    SpellActivationContext Target = new SpellActivationContext(SpellTargets, TargetTerritory);
                    if (Map.SorcererStreetParams.CanActivateSpellOnTarget(Spell, Spell.Target, Target))
                    {
                        return true;
                    }
                }

                return false;
            }

            protected override void ExecuteSpell()
            {
                List<TerrainSorcererStreet> ListTargetTerritory = new List<TerrainSorcererStreet>(Map.ListSummonedCreature);
                for (int T = ListTargetTerritory.Count - 1; T >= 0; T--)
                {
                    TerrainSorcererStreet TargetTerritory = ListTargetTerritory[T];
                    CreatureCard TargetCreature = TargetTerritory.DefendingCreature;
                    if (TargetCreature == null || (CreatureType == CreatureTypes.Own && TargetTerritory.PlayerOwner != SpellUser) || (CreatureType == CreatureTypes.Defensive
                        && !TargetCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).IsDefensive))
                    {
                        continue;
                    }

                    SpellActivationContext Target = new SpellActivationContext(SpellTargets, TargetTerritory);
                    if (!Map.SorcererStreetParams.CanActivateSpellOnTarget(Spell, Spell.Target, Target))
                    {
                        continue;
                    }

                    Player CreatureOwner = TargetTerritory.PlayerOwner;
                    EnchantHelper.ActivateEnchantOnCreature(Map, Map.GlobalSorcererStreetBattleContext, Spell, Map.ListPlayer.IndexOf(CreatureOwner), TargetCreature, Target);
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
            return new ActionPanelAllCreatureSpellConfirm(Map, SpellContext, EnchantToAdd, ActivePlayerIndex, CreatureType);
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
