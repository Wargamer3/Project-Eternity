using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelSelectCreatureSpell : ActionPanelViewMap
    {
        private ManualSkill EnchantToAdd;
        private readonly List<TerrainSorcererStreet> ListTargetTerritory;
        private double AITimer;
        private bool AIChose;

        private readonly SpellActivationContext SpellContext;

        public ActionPanelSelectCreatureSpell(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill EnchantToAdd, List<TerrainSorcererStreet> ListTargetTerritory)
            : base("Select Creature Spell", Map, true)
        {
            this.SpellContext = SpellContext;
            this.EnchantToAdd = EnchantToAdd;
            this.ListTargetTerritory = ListTargetTerritory;
        }

        public override void OnSelect()
        {
            base.OnSelect();
            SpellContext.Source.CreatureTargetSelection = this;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            Player SpellUser = SpellContext.SpellUser;
            if (!SpellUser.IsPlayerControlled)
            {
                if (AIChose)
                {
                    return;
                }

                TerrainSorcererStreet Planned = PlannedTerrain(SpellUser);
                if (Planned == null || !ListTargetTerritory.Contains(Planned))
                {
                    AIChose = true;
                    SorcererStreetAudio.PlaySpellMissed(Map);
                    if (SpellContext.TerritoryAbility != null)
                    {
                        ActionPanelSpellChoiceMessage.ShowCastFailure(Map, SpellUser, SpellContext.CastingCard, SpellContext.Source, "The selected territory is no longer available.");
                        return;
                    }

                    ActionPanelCardSelectionPhase.AbandonCard(Map, SpellContext.CastingCard);
                    RemoveFromPanelList(this);
                    RestoreCamera();
                    return;
                }

                if (Camera == null)
                {
                    AIChose = true;
                    ActiveTerrain = Planned;
                    ConfirmTerrain(SpellUser);
                    return;
                }

                UpdateCamera();
                SetTarget();
                if (!MoveCursorToTerrain(gameTime, Planned))
                {
                    return;
                }

                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer > 0.6)
                {
                    AIChose = true;
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    ConfirmTerrain(SpellUser);
                }

                return;
            }

            base.DoUpdate(gameTime);

            if (ActiveInputManager.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                ConfirmTerrain(SpellUser);
            }
            else if (ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                RemoveFromPanelList(this);
                RestoreCamera();
            }
        }

        private void ConfirmTerrain(Player SpellUser)
        {
            if (ActiveTerrain != null && ListTargetTerritory.Contains(ActiveTerrain))
            {
                AddToPanelListAndSelect(new ActionPanelCreatureSpellConfirm(Map, new SpellActivationContext(SpellContext, ActiveTerrain), EnchantToAdd, ActiveTerrain));
            }
        }

        private TerrainSorcererStreet PlannedTerrain(Player SpellUser)
        {
            if (SpellContext.TerritoryAbility != null && SpellContext.TerritoryAbility.AITargetTerritory != null)
            {
                return SpellContext.TerritoryAbility.AITargetTerritory;
            }

            if (Map.PendingAISpellContext != null && Map.PendingAISpellContext.Terrain != null)
            {
                return Map.PendingAISpellContext.Terrain;
            }

            if (ListTargetTerritory.Count == 0)
            {
                return null;
            }

            return ListTargetTerritory[0];
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSelectCreatureSpell(Map, SpellContext, EnchantToAdd, ListTargetTerritory);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);
        }

        public override string ToString()
        {
            return "Select a creature to target. When you use this command, your turn will end.";
        }
    }
}
